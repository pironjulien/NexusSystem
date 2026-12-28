namespace Nexus.Core;

/// <summary>What a check for updates found out, the first that applies.</summary>
public enum CheckOutcome
{
    /// <summary>The Store did not take an update.</summary>
    StoreFailed,
    /// <summary>A newer version is published and still has to be asked for.</summary>
    Waiting,
    /// <summary>The published version of an installed product could not be read (no network): nothing says it is up to date,
    /// even when the maintenance task, which starts without a network too, was started.</summary>
    Unverified,
    /// <summary>Updates run in the background.</summary>
    Started,
    UpToDate,
}

public enum StoreUpdate
{
    Updated,
    /// <summary>winget succeeded, but Windows still has the former version.</summary>
    Unconfirmed,
    Failed,
}

/// <summary>The decisions behind the hub's buttons and messages, without any window, so that the tests cover them.</summary>
public static class HubDecisions
{
    /// <summary>
    /// What "Install all" asks for: every fitting product that is missing or late, all of them when none is. An opt-in
    /// product (NexusFree: SYSTEM rights) counts only for an update of the version found here; its own card installs it. The pack's engine leaves it
    /// out too, but the hub named it and so undid that.
    /// </summary>
    public static IReadOnlyList<string> InstallAll(IEnumerable<(string Key, bool Installed, bool UpdateAvailable)> fitting)
    {
        var offered = fitting.Where(p => p.UpdateAvailable || !PackProduct.All.Any(pack => pack.Key == p.Key && pack.OptIn)).ToList();
        var wanted = offered.Where(p => !p.Installed || p.UpdateAvailable).ToList();
        return (wanted.Count > 0 ? wanted : offered).Select(p => p.Key).ToList();
    }

    public static CheckOutcome Check(bool storeFailed, bool waiting, bool started, bool unverified) =>
        storeFailed ? CheckOutcome.StoreFailed : waiting ? CheckOutcome.Waiting : unverified ? CheckOutcome.Unverified
        : started ? CheckOutcome.Started : CheckOutcome.UpToDate;

    /// <summary>
    /// The late products still to be asked for, and whether some of the others are being updated:
    /// <paramref name="asked"/> holds the products whose update was just started.
    /// </summary>
    public static (IReadOnlyList<string> Waiting, bool Started) Late(IReadOnlyCollection<string> late, IReadOnlySet<string> asked) =>
        (late.Where(key => !asked.Contains(key)).ToList(), late.Any(asked.Contains));

    /// <summary>A Store update counts once Windows has the published version, not when winget says so.</summary>
    public static StoreUpdate Store(bool succeeded, string? installed, string? published) =>
        !succeeded ? StoreUpdate.Failed
        : installed is not null && (published is null || ProductState.CompareVersions(installed, published) >= 0) ? StoreUpdate.Updated : StoreUpdate.Unconfirmed;
}

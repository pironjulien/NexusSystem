namespace Nexus.Core;

/// <summary>What a check for updates found out, the first that applies.</summary>
public enum CheckOutcome
{
    /// <summary>The Store did not take an update.</summary>
    StoreFailed,
    /// <summary>A newer version is published and still has to be asked for.</summary>
    Waiting,
    /// <summary>A newer version is published and the maintenance runs: it alone decides which products it installs, so nothing is
    /// said to be updating.</summary>
    MaintenanceRuns,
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

    public static CheckOutcome Check(bool storeFailed, bool waiting, bool maintenance, bool started, bool unverified) =>
        storeFailed ? CheckOutcome.StoreFailed : waiting ? maintenance ? CheckOutcome.MaintenanceRuns : CheckOutcome.Waiting : unverified ? CheckOutcome.Unverified
        : started ? CheckOutcome.Started : CheckOutcome.UpToDate;

    /// <summary>
    /// The late products still to be asked for, and whether some of the others are being updated:
    /// <paramref name="asked"/> holds the products that said they started their own update, never those left to the maintenance.
    /// </summary>
    public static (IReadOnlyList<string> Waiting, bool Started) Late(IReadOnlyCollection<string> late, IReadOnlySet<string> asked) =>
        (late.Where(key => !asked.Contains(key)).ToList(), late.Any(asked.Contains));

    /// <summary>
    /// The window at start, in screen pixels: 1294 x 800 at 100 % (800 × the golden ratio), as large at any display scale,
    /// inside the screen's work area.
    /// </summary>
    public static (int X, int Y, int Width, int Height) StartBounds((int X, int Y) at, uint dpi, (int X, int Y, int Width, int Height) work)
    {
        var width = Math.Min((int)(1294 * dpi / 96), work.Width);
        var height = Math.Min((int)(800 * dpi / 96), work.Height);
        return (Math.Clamp(at.X, work.X, work.X + work.Width - width), Math.Clamp(at.Y, work.Y, work.Y + work.Height - height), width, height);
    }

    /// <summary>A Store update counts once Windows has the published version, not when winget says so.</summary>
    public static StoreUpdate Store(bool succeeded, string? installed, string? published) =>
        !succeeded ? StoreUpdate.Failed
        : installed is not null && (published is null || ProductState.CompareVersions(installed, published) >= 0) ? StoreUpdate.Updated : StoreUpdate.Unconfirmed;
}

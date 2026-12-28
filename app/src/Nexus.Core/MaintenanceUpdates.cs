using System.ComponentModel;
using System.Diagnostics;
using System.Text.Json;

namespace Nexus.Core;

/// <summary>A completed observation, not proof that a cached plugin is loaded in a conversation.</summary>
public sealed record MaintenanceProfile(string Key, string State, string? PluginVersion, bool ActivationPending, string? Reason);

public sealed record MaintainedProduct(string Key, string? PublishedVersion, string? InstalledVersion,
    IReadOnlyList<string> LoadedVersions, string State, string? Message, IReadOnlyList<MaintenanceProfile> Profiles);

public sealed record MaintenanceState(string State, DateTimeOffset? CheckedAt, DateTimeOffset? NextCheckAt,
    bool ActivationPending, bool Retryable, IReadOnlyList<MaintainedProduct> Products, string? ManagerVersion = null, long? DurationMs = null)
{
    /// <summary>A missed maintenance cycle or a future timestamp must not look like a current observation.</summary>
    public bool IsFresh(DateTimeOffset now) => CheckedAt is { } at && at <= now && now - at <= TimeSpan.FromHours(2);
}

/// <summary>
/// The public NexusSystem maintenance worker owns installation and retries. The hub only reads its receipt and
/// asks Task Scheduler to run the already registered task; it never executes an installer or restarts an AI.
/// </summary>
public static class MaintenanceUpdates
{
    public const string TaskName = "NexusSystem Update";

    public static string Root(UserFolders folders) => Path.Combine(folders.Nexus, "nexussystem", "maintenance");
    /// <summary>The durable maintenance engine the task starts (NexusMaintenance.exe, published with each catalog release).</summary>
    public static string ExecutablePath(UserFolders folders) => Path.Combine(Root(folders), MaintenanceServices.EngineName);
    /// <summary>The PowerShell worker of releases up to 1.6.54: it hands over to the engine at its next published update.</summary>
    public static string ScriptPath(UserFolders folders) => Path.Combine(Root(folders), "get-nexus.ps1");
    public static string StatusPath(UserFolders folders) => Path.Combine(folders.Nexus, "status", "nexussystem-update.json");
    /// <summary>Left by the app when the user asks for updates: the next run is due whatever the last receipt says, then removes it.</summary>
    public static string RequestedPath(UserFolders folders) => Path.Combine(Root(folders), "requested");
    /// <summary>One compact JSON line per finished run (history.jsonl, then history.1.jsonl past 1 MB).</summary>
    public static string HistoryPath(UserFolders folders) => Path.Combine(Root(folders), "history.jsonl");
    /// <summary>What a run could not record elsewhere: a start refused by the lock, a receipt it could not write.</summary>
    public static string ErrorLogPath(UserFolders folders) => Path.Combine(Root(folders), "errors.log");
    /// <summary>Each product installer's output, the newest 20 kept (successful ones end in .ok.log).</summary>
    public static string InstallerLogFolder(UserFolders folders) => Path.Combine(Root(folders), "logs");
    /// <summary>The Microsoft Store app's package family: Windows keeps that app's files under its LocalCache.</summary>
    public const string StorePackageFamily = "julienpiron.fr.NexusSystem_yq2nr3sn86fpg";
    /// <summary>The app's own error log: the Store app's copy (Windows redirects it into the package's LocalCache), then
    /// the one of an app run outside the package (development).</summary>
    public static IReadOnlyList<string> AppLogPaths(UserFolders folders) =>
    [
        Path.Combine(folders.LocalAppData, "Packages", StorePackageFamily, "LocalCache", "Local", "NexusSystem", "app.log"),
        Path.Combine(folders.LocalAppData, "NexusSystem", "app.log"),
    ];
    public static bool IsInstalled(UserFolders folders) => File.Exists(ExecutablePath(folders)) || File.Exists(ScriptPath(folders));
    /// <summary>A copied script is not a completed registration; failed first installs must be repairable.</summary>
    public static bool IsRegistered()
    {
        try
        {
            var command = RequestCommand();
            command.ArgumentList[0] = "/Query";
            using var process = Process.Start(command);
            if (process is null) return false;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process.WaitForExit(3000) && process.ExitCode == 0;
        }
        catch (Exception error) when (error is Win32Exception or IOException or InvalidOperationException) { return false; }
    }
    /// <summary>The products the task updates, NexusKeypad included: it no longer updates itself (1.8.12).</summary>
    public static bool Supports(Product product) => MaintenanceProduct.All.Any(maintained => maintained.Key == product.Key);

    public static MaintenanceState? Read(UserFolders folders)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(StatusPath(folders)));
            return Parse(document.RootElement);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return null; // A missing or partially replaced receipt is unknown, never up to date.
        }
    }

    static MaintenanceState? Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schema", out var schema) ||
            schema.ValueKind != JsonValueKind.Number || !schema.TryGetInt32(out var number) || number != 1 ||
            Text(root, "state") is not { } state) return null;
        var products = new List<MaintainedProduct>();
        foreach (var product in Array(root, "products"))
        {
            if (Text(product, "key") is not { Length: > 0 } key) continue;
            var profiles = Array(product, "profiles").Where(profile => Text(profile, "key") is { Length: > 0 })
                .Select(profile => new MaintenanceProfile(Text(profile, "key")!, Text(profile, "state") ?? "unknown",
                    Text(profile, "pluginVersion"), Flag(profile, "activationPending"), Text(profile, "reason"))).ToList();
            var loaded = Array(product, "loadedVersions").Where(value => value.ValueKind == JsonValueKind.String)
                .Select(value => value.GetString()!).Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.Ordinal).ToList();
            products.Add(new MaintainedProduct(key, Text(product, "publishedVersion"), Text(product, "installedVersion"),
                loaded, Text(product, "state") ?? "unknown", Text(product, "message"), profiles));
        }
        // managerVersion and durationMs arrived in 1.12.6: absent from older receipts, then null.
        long? duration = root.TryGetProperty("durationMs", out var ms) && ms.ValueKind == JsonValueKind.Number && ms.TryGetInt64(out var value) ? value : null;
        return new MaintenanceState(state, Date(root, "checked_at"), Date(root, "nextCheckAt"),
            Flag(root, "activationPending"), Flag(root, "retryable"), products, Text(root, "managerVersion"), duration);
    }

    static string? Text(JsonElement value, string key) => value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty(key, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;
    static bool Flag(JsonElement value, string key) => value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty(key, out var item) && item.ValueKind == JsonValueKind.True;
    static DateTimeOffset? Date(JsonElement value, string key) => DateTimeOffset.TryParse(Text(value, key), out var at) ? at : null;
    static List<JsonElement> Array(JsonElement value, string key) => value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty(key, out var items) && items.ValueKind == JsonValueKind.Array ? items.EnumerateArray().ToList() : [];

    /// <summary>Only the fixed task is requested. No command from the status file is executable.</summary>
    public static ProcessStartInfo RequestCommand()
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in new[] { "/Run", "/TN", TaskName }) start.ArgumentList.Add(argument);
        return start;
    }

    /// <summary>
    /// The products a requested run brings up to date: installed ones whose version it can verify, none when this PC's
    /// settings turn automatic updates off, never a skipped one nor one the last run left alone (every AI app has it off
    /// or through the user's own declaration: such a row carries no published version).
    /// </summary>
    public static IReadOnlySet<string> Covered(UserFolders folders)
    {
        try
        {
            if (LocalSettings.AutoUpdateDisabled(folders)) return new HashSet<string>();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return new HashSet<string>(); } // the run fails too
        var settings = LocalSettings.Read(folders);
        var left = Read(folders)?.Products.Where(row => row is { State: "kept", PublishedVersion: null }).Select(row => row.Key).ToList() ?? [];
        return MaintenanceProduct.All.Where(product => !settings.Skips(product.Key) && !left.Contains(product.Key) && ProductUpdates.OnThisPc(product.Product, folders) is not null)
            .Select(product => product.Key).ToHashSet();
    }

    public static async Task<UpdateRequest> RequestAsync(UserFolders folders, CancellationToken cancel = default)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            cancel.ThrowIfCancellationRequested();
            // The task takes no argument: without this file, a run less than an hour after the last one checks nothing.
            await File.WriteAllTextAsync(RequestedPath(folders), "", timeout.Token).ConfigureAwait(false);
            using var process = Process.Start(RequestCommand());
            if (process is null) return UpdateRequest.Unreachable;
            // Drain both pipes while Task Scheduler answers. Cancellation never terminates the maintenance task.
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var error = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            await Task.WhenAll(output, error).ConfigureAwait(false);
            return process.ExitCode == 0 ? UpdateRequest.Started : UpdateRequest.Unreachable;
        }
        catch (Exception error) when (error is Win32Exception or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            return UpdateRequest.Unreachable;
        }
    }
}

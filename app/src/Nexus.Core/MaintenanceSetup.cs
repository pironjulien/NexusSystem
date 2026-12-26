using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Nexus.Core;

/// <summary>The engine the "NexusSystem Update" task starts, with its arguments.</summary>
public sealed record MaintenanceEngine(string Path, string Arguments, bool Development);

/// <summary>An engine file and the SHA-256 it must have (its release's SHA256SUMS.txt line).</summary>
public sealed record EngineFile(string Path, string Sha256);

/// <summary>
/// Installs the hourly maintenance: the native engine of a NexusSystem release at its durable path
/// (~\.nexus\nexussystem\maintenance\NexusMaintenance.exe, a running engine renamed aside and never stopped, the
/// previous one restored when the replacement fails), then the "NexusSystem Update" task that starts it directly,
/// through the Task Scheduler API. The engine itself (--install, --install-maintenance, --maintain) and the app use it;
/// get-nexus.ps1 only fetches and checks the engine. Each outside effect is virtual so tests run on a throwaway profile.
/// </summary>
public partial class MaintenanceSetup(UserFolders folders)
{
    public const string TaskDescription = "Verified Nexus releases; installed products and existing active AI routes only. Sessions are preserved.";
    const string Owner = "pironjulien";

    public UserFolders Folders { get; } = folders;

    /// <summary>The catalog release this build belongs to: get-nexus.ps1's $NexusMaintenanceVersion, set at build time.</summary>
    public static string CatalogVersion { get; } = typeof(MaintenanceSetup).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == "NexusCatalogVersion")?.Value ?? throw new InvalidOperationException("This build carries no catalog version.");

    public virtual ScheduledTaskState? ReadTask() => ScheduledTasks.Read(MaintenanceUpdates.TaskName);

    public virtual void RegisterTask(string xml) => ScheduledTasks.Register(MaintenanceUpdates.TaskName, xml);

    public virtual void StartTask() => ScheduledTasks.Run(MaintenanceUpdates.TaskName);

    /// <summary>Runs an engine without a window and waits for its verdict.</summary>
    public virtual int RunEngine(string path, IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo(path) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{path} did not start.");
        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>The last step of a replacement: the checked copy takes the engine's path.</summary>
    protected virtual void MoveIntoPlace(string temporary, string destination) => MaintenanceServices.Replace(temporary, destination);

    /// <summary>The step before it: the engine in place is renamed out of the way.</summary>
    protected virtual void MoveAside(string durable, string previous) => MaintenanceServices.Replace(durable, previous);

    /// <summary>
    /// The engine the task starts; null when automatic updates are turned off in nexussystem.json. On the author's
    /// workstation, developmentCoordinator names an engine built from the repository (app/tools/maintenance-dev.ps1):
    /// it is qualified with --current and no public engine is installed. Otherwise the checked engine file becomes the
    /// durable one; with a test release (the pack check), the task names that release's catalogue and engine folder.
    /// </summary>
    public MaintenanceEngine? PrepareEngine(EngineFile source, TestRelease? test)
    {
        if (JsonFiles.Read(LocalSettings.FilePath(Folders)) is { ValueKind: JsonValueKind.Object } choices)
        {
            if (Property(choices, "autoUpdate") is { ValueKind: JsonValueKind.False }) return null;
            if (Property(choices, "developmentCoordinator") is { } selected)
            {
                if (selected.ValueKind != JsonValueKind.String || selected.GetString() is not { } path || !LocalPath().IsMatch(path) ||
                    !Path.GetFileName(path).Equals(MaintenanceServices.EngineName, StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
                    throw new InvalidOperationException("developmentCoordinator must name an existing local absolute NexusMaintenance.exe built from the repository; no public engine was installed.");
                return new MaintenanceEngine(Path.GetFullPath(path), "--current", true);
            }
        }
        var durable = MaintenanceUpdates.ExecutablePath(Folders);
        InstallEngineFile(source, durable);
        var arguments = test is null ? "" : $"--test-catalog \"{Folder(test.Catalog)}\" --test-engines \"{Folder(test.Engines)}\"";
        return new MaintenanceEngine(durable, arguments, false);
    }

    static string Folder(string path) => Path.GetFullPath(path).TrimEnd('\\', '/');

    static JsonElement? Property(JsonElement value, string name) =>
        value.EnumerateObject().Where(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Select(p => (JsonElement?)p.Value).FirstOrDefault();

    [GeneratedRegex(@"^[a-zA-Z]:[\\/]")]
    private static partial Regex LocalPath();

    /// <summary>
    /// The checked engine at its durable path. Nothing is written when it is already there. A running engine is renamed
    /// aside (NexusMaintenance.previous.exe, or a unique name while an older one still runs), never stopped; if the new
    /// file cannot take its place, the previous one is put back. Engines set aside are removed once nothing runs them.
    /// </summary>
    public void InstallEngineFile(EngineFile source, string durable) => InstallEngineFile(source, durable, returning: false);

    /// <param name="returning">The file in place is the engine that did not run here: it may be deleted if Windows does
    /// not let it be renamed. A working engine never is: held by another program, it stays and the update is tried again a day later.</param>
    void InstallEngineFile(EngineFile source, string durable, bool returning)
    {
        if (!MaintenanceServices.Sha256(source.Path).Equals(source.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"SHA-256 mismatch for {Path.GetFileName(source.Path)}: it is not the published engine.");
        var folder = Path.GetDirectoryName(durable)!;
        Directory.CreateDirectory(folder);
        if (Holds(durable, source.Sha256))
        {
            RemoveSetAside(folder);
            return;
        }
        if (Path.GetFullPath(source.Path).Equals(Path.GetFullPath(durable), StringComparison.OrdinalIgnoreCase)) return;
        var temporary = $"{durable}.{Environment.ProcessId}.tmp";
        try
        {
            // Written to the disk before the renames: Windows journals those, not the file's bytes, and a power cut could
            // leave an engine full of zeros at the path the task starts. A new file, so no read-only attribute either.
            using (var from = new FileStream(source.Path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            using (var to = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                from.CopyTo(to);
                to.Flush(flushToDisk: true);
            }
            if (!MaintenanceServices.Sha256(temporary).Equals(source.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The engine copy differs from the checked file; nothing was replaced.");
            string? aside = null;
            if (File.Exists(durable)) aside = SetAside(durable, source.Path, returning);
            try { MoveIntoPlace(temporary, durable); }
            catch when (aside is { Length: > 0 } && !File.Exists(durable))
            {
                File.Move(aside, durable); // restored: the task keeps its working engine
                throw;
            }
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
        RemoveSetAside(folder);
    }

    /// <summary>
    /// The engine set aside by the last replacement takes its path back, because the new one does not run on this PC
    /// (blocked or removed by an antivirus, or crashing): without it the task would start nothing, for good. An
    /// engine that is neither missing, unreadable nor the failed one was installed meanwhile and is left there. False
    /// when no engine set aside has this SHA-256.
    /// </summary>
    public bool RestoreEngine(string durable, string sha256, string failedSha256)
    {
        try { if (File.Exists(durable) && !MaintenanceServices.Sha256(durable).Equals(failedSha256, StringComparison.OrdinalIgnoreCase)) return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* blocked: replaced below */ }
        var folder = Path.GetDirectoryName(durable)!;
        if (!Directory.Exists(folder)) return false;
        Exception? unread = null;
        foreach (var aside in Directory.EnumerateFiles(folder, "NexusMaintenance.previous*.exe").ToList())
        {
            try
            {
                if (!MaintenanceServices.Sha256(aside).Equals(sha256, StringComparison.OrdinalIgnoreCase)) continue;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                unread = error;  // held for a moment (an antivirus reads what was just renamed): not "no copy left"
                continue;
            }
            InstallEngineFile(new EngineFile(aside, sha256), durable, returning: true);
            return true;
        }
        return unread is null ? false : throw new IOException($"An engine set aside cannot be read yet ({unread.Message}).", unread);
    }

    /// <summary>The file exists with these bytes; one that cannot be read (an antivirus blocks it) does not.</summary>
    static bool Holds(string file, string sha256)
    {
        try { return File.Exists(file) && MaintenanceServices.Sha256(file).Equals(sha256, StringComparison.OrdinalIgnoreCase); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// Frees the durable path: its file is renamed aside. One that Windows does not let be renamed (Microsoft Defender
    /// keeps an infected file in place, unreadable, until it has dealt with it) is deleted instead, and "" returned:
    /// there is nothing to put back; only when the previous engine comes back (<paramref name="returning"/>).
    /// <paramref name="kept"/>, the file being installed, is never the one replaced: when the previous engine comes back
    /// it is that very copy, the last good one (2026-12-22, seen with Defender itself).
    /// </summary>
    string SetAside(string durable, string kept, bool returning)
    {
        var folder = Path.GetDirectoryName(durable)!;
        var previous = Path.Combine(folder, "NexusMaintenance.previous.exe");
        if (Path.GetFullPath(kept).Equals(Path.GetFullPath(previous), StringComparison.OrdinalIgnoreCase))
            previous = Path.Combine(folder, $"NexusMaintenance.previous-{Guid.NewGuid():N}.exe");
        try { File.Delete(previous); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The previous engine still runs: this one steps aside under its own name.
            previous = Path.Combine(folder, $"NexusMaintenance.previous-{Guid.NewGuid():N}.exe");
        }
        try { MoveAside(durable, previous); }
        catch (IOException) when (returning)
        {
            File.Delete(durable);  // still refused: the caller tries again later, nothing was lost
            return "";
        }
        return previous;
    }

    /// <summary>Removes engines set aside under a unique name; Windows refuses to delete one that still runs.</summary>
    static void RemoveSetAside(string folder)
    {
        foreach (var old in Directory.EnumerateFiles(folder, "NexusMaintenance.previous-*.exe"))
        {
            try { File.Delete(old); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* still running: next time */ }
        }
    }

    /// <summary>
    /// Registers the task that starts the engine directly, at sign-in and every hour, one at a time. A task its owner
    /// disabled stays disabled. The PowerShell worker of releases up to 1.6.54 is removed. Started only when asked,
    /// enabled and not already running.
    /// </summary>
    public void Register(MaintenanceEngine engine, bool start)
    {
        var previous = ReadTask();
        var enabled = previous?.Enabled ?? true;
        RegisterTask(ScheduledTasks.HourlyTaskXml(TaskDescription, engine.Path, engine.Arguments, enabled, DateTimeOffset.Now));
        var legacy = MaintenanceUpdates.ScriptPath(Folders);
        if (File.Exists(legacy)) File.Delete(legacy);
        if (start && enabled && previous?.Running != true) StartTask();
    }

    /// <summary>The engine, then its task; null when automatic updates are turned off.</summary>
    public MaintenanceEngine? Install(EngineFile source, TestRelease? test, bool start)
    {
        var engine = PrepareEngine(source, test);
        if (engine is not null) Register(engine, start);
        return engine;
    }

    /// <summary>
    /// The hand-over (get-nexus.ps1 -Maintain, also how the PowerShell worker of releases up to 1.6.54 hands over): this
    /// release's engine runs the cycle as current, then the task is pointed at it, so an interrupted hand-over is simply
    /// completed by the next run.
    /// </summary>
    public int Handover(EngineFile source, bool force)
    {
        var engine = PrepareEngine(source, null);
        if (engine is null) return 0;
        List<string> arguments = ["--current"];
        if (force) arguments.Add("--force");
        var code = RunEngine(engine.Path, arguments);
        Register(engine, start: false);
        return code;
    }

    /// <summary>
    /// The last check as JSON, read only: a missing or foreign receipt is "pending", and one older than two hourly
    /// cycles (or dated in the future) is "stale", never a live health claim.
    /// </summary>
    public static string Status(UserFolders folders, DateTimeOffset now)
    {
        JsonObject? state = null;
        try { state = File.Exists(MaintenanceUpdates.StatusPath(folders)) ? JsonNode.Parse(File.ReadAllText(MaintenanceUpdates.StatusPath(folders))) as JsonObject : null; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { /* unknown: pending */ }
        if (state is null || state["schema"] is not JsonValue schema || !schema.TryGetValue<int>(out var number) || number != 1)
        {
            state = new JsonObject
            {
                ["schema"] = 1, ["state"] = "pending", ["checked_at"] = null, ["latest"] = null, ["catalogue"] = null,
                ["products"] = new JsonArray(), ["message"] = "Maintenance has not completed a check.",
            };
        }
        else if (state["checked_at"] is not JsonValue at || !at.TryGetValue<string>(out var text) ||
            !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var checkedAt) || checkedAt > now || now - checkedAt > TimeSpan.FromHours(2))
        {
            state["state"] = "stale";
            state["message"] = "The last maintenance check is older than two hourly cycles.";
        }
        // Where to read what happened before this receipt: paths only, read from nothing.
        var apps = new JsonArray([.. MaintenanceUpdates.AppLogPaths(folders).Select(path => (JsonNode?)JsonValue.Create(path))]);
        state["logs"] = new JsonObject
        {
            ["status"] = MaintenanceUpdates.StatusPath(folders),
            ["history"] = MaintenanceUpdates.HistoryPath(folders),
            ["installers"] = MaintenanceUpdates.InstallerLogFolder(folders),
            ["errors"] = MaintenanceUpdates.ErrorLogPath(folders),
            ["app"] = apps,
        };
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            state.WriteTo(writer);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// An existing Store installation may predate the maintenance task: existing engines need it once. A
    /// task whose engine is missing needs it again, whatever the products. Reading the installation files only selects
    /// the bootstrap; it never reports a running connection or executes those engines.
    /// </summary>
    public static bool NeedsBootstrap(UserFolders folders, bool? taskRegistered = null)
    {
        var installed = MaintenanceUpdates.IsInstalled(folders);
        var registered = taskRegistered ?? MaintenanceUpdates.IsRegistered();
        if (installed && registered) return false;
        try
        {
            var choices = LocalSettings.FilePath(folders);
            if (File.Exists(choices))
            {
                using var settings = JsonDocument.Parse(File.ReadAllText(choices), new JsonDocumentOptions
                    { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
                if (settings.RootElement.ValueKind != JsonValueKind.Object) return false;
                if (settings.RootElement.EnumerateObject().Any(property => property.Name.Equals("autoUpdate", StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.False)) return false;
                // The author's workstation: its task starts another engine, which is not this one missing.
                if (registered && settings.RootElement.EnumerateObject().Any(property => property.Name.Equals("developmentCoordinator", StringComparison.OrdinalIgnoreCase))) return false;
            }
            // A task without its engine (removed, or a replacement cut short): maintenance was there, whatever the products.
            if (registered && !installed) return true;
            if (WindowsRuntime.ReadInstallation(folders) is not null) return true;
            var browser = Path.Combine(folders.LocalAppData, "NexusBrowser");
            using var installation = JsonDocument.Parse(File.ReadAllText(Path.Combine(browser, "current.json")));
            var root = installation.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("exe", out var executable) ||
                executable.ValueKind != JsonValueKind.String || executable.GetString() is not { } path ||
                !Path.IsPathFullyQualified(path) || !Path.GetFileName(path).Equals("NexusBrowser.exe", StringComparison.OrdinalIgnoreCase)) return false;
            return Path.GetFullPath(path).StartsWith(Path.GetFullPath(browser) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            return false; // Unreadable choices or no existing engine: do not infer permission for a bootstrap.
        }
    }

    static readonly Lazy<HttpClient> Http = new(() =>
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NexusSystem-setup");
        return http;
    });

    /// <summary>
    /// The engine of this build's own catalog release for this PC's architecture, downloaded next to its durable path
    /// (never under %LOCALAPPDATA%, which an MSIX app such as this one sees virtualized), checked against that
    /// release's SHA256SUMS.txt and its build provenance (Provenance).
    /// </summary>
    public virtual async Task<EngineFile> DownloadEngineAsync(CancellationToken cancel)
    {
        var tag = "v" + CatalogVersion;
        var name = MaintenanceServices.PublishedEngineName;
        var release = $"https://github.com/{Owner}/NexusSystem/releases/download/{tag}";
        var manifest = await Http.Value.GetStringAsync(new Uri($"{release}/SHA256SUMS.txt"), cancel).ConfigureAwait(false);
        var expected = ReleaseRules.ExpectedSha256(manifest, name);
        var bytes = await HttpRetry.GetAsync(new Uri($"{release}/{name}"), (url, token) => HttpRetry.BytesAsync(Http.Value, url, MaintenanceServices.StallTimeout, token), cancel).ConfigureAwait(false);
        if (!Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"SHA-256 mismatch for {name} of NexusSystem {tag}: the download is not the published file.");
        // Signed by NexusSystem's release workflow from this very tag, checked before the file exists on disk.
        await Provenance.VerifyAsync(Http.Value, "NexusSystem", tag, expected, [new("NexusSystem", $"refs/tags/{tag}")], cancel).ConfigureAwait(false);
        var folder = MaintenanceUpdates.Root(Folders);
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, $"NexusMaintenance.download-{Environment.ProcessId}.tmp");
        await File.WriteAllBytesAsync(file, bytes, cancel).ConfigureAwait(false);
        return new EngineFile(file, expected);
    }

    /// <summary>The app's start: an existing installation without the maintenance task, or without its engine, gets it from this build's release.</summary>
    public async Task<int> BootstrapAsync(CancellationToken cancel = default)
    {
        if (!NeedsBootstrap(Folders)) return 0;
        var download = await DownloadEngineAsync(cancel).ConfigureAwait(false);
        try
        {
            Install(download, null, start: true);
            return 0;
        }
        finally
        {
            if (File.Exists(download.Path)) File.Delete(download.Path);
        }
    }

    /// <summary>The running engine as its own source, checked against a test release's SHA256SUMS.txt when there is one.</summary>
    public static EngineFile Self(TestRelease? test)
    {
        var path = Environment.ProcessPath ?? throw new InvalidOperationException("The engine's own file is unknown.");
        var own = MaintenanceServices.Sha256(path);
        if (test is not null)
        {
            var name = MaintenanceServices.PublishedEngineName;
            var expected = ReleaseRules.ExpectedSha256(File.ReadAllText(Path.Combine(test.Engines, "SHA256SUMS.txt"), Encoding.UTF8), name);
            if (!expected.Equals(own, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"SHA-256 mismatch for {name} in {test.Engines}.");
        }
        return new EngineFile(path, own);
    }
}

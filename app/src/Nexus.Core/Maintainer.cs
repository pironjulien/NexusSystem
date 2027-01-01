using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nexus.Core;

/// <summary>
/// The hourly maintenance (NexusMaintenance.exe, started by the "NexusSystem Update" task): published releases only,
/// installed products and existing active routes only, running sessions preserved. Exit codes: 0 checked or current,
/// 2 pending (including another run), 1 failed. A loaded version means a live process, never a cache.
/// </summary>
public sealed partial class Maintainer(MaintenanceServices services)
{
    UserFolders Folders => services.Folders;

    public async Task<int> RunAsync(bool current, bool force, CancellationToken cancel = default)
    {
        var code = await RunOnceAsync(current, force, cancel).ConfigureAwait(false);
        // "Check for updates" clicked during this run, due or not: the start it asked for met this run's lock. Once only: a
        // mark that cannot be removed waits for the next hourly run.
        return carriedOut && File.Exists(MaintenanceUpdates.RequestedPath(Folders)) ? await RunOnceAsync(current, force, cancel).ConfigureAwait(false) : code;
    }

    /// <summary>This process held the lock and did not hand over: a refused run or a newer engine leaves the request to the other one.</summary>
    bool carriedOut;

    async Task<int> RunOnceAsync(bool current, bool force, CancellationToken cancel)
    {
        carriedOut = false;
        var root = MaintenanceUpdates.Root(Folders);
        Directory.CreateDirectory(root);
        // The file lock is released by Windows even after an interrupted run. No stale lock heuristics or process kills.
        // Readable while held (FileShare.Read, never writable): it names the run holding it.
        var lockPath = Path.Combine(root, "maintenance.lock");
        var mode = current ? "current" : force ? "forced" : "hourly";
        FileStream gate;
        try { gate = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read); }
        catch (IOException)
        {
            // Another run holds the lock: the expected outcome of a start during a run (the hourly task while a forced
            // run works), recorded in the history, not in errors.log (it was an "error" there until 2026-12-13).
            services.AppendHistory(new MaintenanceReceipt
            {
                ManagerVersion = services.ManagerVersion, State = "skipped", DurationMs = 0,
                Message = $"Not run (process {Environment.ProcessId}): {LockHolder(lockPath)} holds maintenance.lock. Exit code 2.",
            }.ToHistoryLine(null));
            return 2;
        }
        carriedOut = true;
        // A finished run empties the lock (below): a name still there is a run whose process ended without recording
        // its outcome (killed, the PC shut down, or an engine before 1.12.14 that skipped a check not yet due).
        string? vanished = null, lockStart = null;
        try
        {
            if (gate.Length > 0)
            {
                using var leftover = JsonDocument.Parse(new StreamReader(gate, leaveOpen: true).ReadToEnd());
                vanished = Holder(leftover.RootElement);
                lockStart = leftover.RootElement.Text("startedAt");
            }
        }
        catch (Exception error) when (error is IOException or JsonException) { /* unreadable: an engine before 1.12.9 */ }
        try
        {
            gate.Position = 0;
            gate.SetLength(0);
            using (var holder = new Utf8JsonWriter(gate))
            {
                holder.WriteStartObject();
                holder.WriteString("engine", services.ManagerVersion);
                holder.WriteNumber("pid", Environment.ProcessId);
                holder.WriteString("mode", mode);
                holder.WriteString("startedAt", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
                holder.WriteEndObject();
            }
            gate.Flush();
        }
        catch (IOException) { /* the lock still holds; only its name is missing */ }
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var work = Path.Combine(root, $"run-{Environment.ProcessId}");
        var state = new MaintenanceReceipt { ManagerVersion = services.ManagerVersion, Mode = mode };
        services.Clock.Reset();
        string? bootstrap = null, resumed = null, statusError = null;
        PublishedFile? successor = null;
        var own = "";
        var refusedNow = false;
        JsonElement? previous = null;
        int? result = null;
        var preserve = false;
        try
        {
            try
            {
                // "Check for updates" in the app: this run is due now. Only a mark it saw is removed: one left later is another request.
                // A mark that cannot be removed only makes the next run due too.
                var requested = File.Exists(MaintenanceUpdates.RequestedPath(Folders));
                try { if (requested) File.Delete(MaintenanceUpdates.RequestedPath(Folders)); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* held: next time */ }
                try { previous = JsonFiles.Read(MaintenanceUpdates.StatusPath(Folders)); }
                catch (JsonException error)
                {
                    // Cut short or zeroed by a power cut: as with no receipt, everything is checked, and it is written anew.
                    services.Errors.Error($"Engine {services.ManagerVersion}: the last receipt {MaintenanceUpdates.StatusPath(Folders)} was unreadable and is replaced", error);
                }
                state.Refused = RefusedBefore(previous);  // kept through runs that never reach the engine check (offline)
                if (LocalSettings.AutoUpdateDisabled(Folders))
                {
                    state.State = "disabled";
                    state.Message = "Automatic updates are disabled in nexussystem.json.";
                    result = 0;
                    return 0;
                }
                // Only a run that started after the last receipt was written can have ended without one.
                if (vanished is not null && !(When(lockStart) is { } begun && (When(previous?.Text("checked_at")) is not { } written || begun > written)))
                    vanished = null;
                var ended = vanished is null ? null : $"{char.ToUpperInvariant(vanished[0])}{vanished[1..]} ended without recording its outcome.";
                // The task fires on the same second every hour, while nextCheckAt is the previous start plus one hour:
                // the few hundred milliseconds an engine takes to start decided whether the hourly run was due, and a
                // run not due left no trace (2026-12-18, 02:55, 05:55, 09:55 and 14:55 missing). A check due within
                // the slack is due now, and a run not due says so in the history.
                // Only an hourly receipt dates the next hourly check: a forced, current or handed-over run (its own
                // receipt says so) must not postpone it. A receipt still "checking" is a run that died, never recent.
                // A date more than an hour ahead was written while this PC's clock was ahead: due now.
                if (!force && !current && !requested && previous?.Text("mode") == "hourly" && previous?.Text("state") != "checking" &&
                    previous?.Text("nextCheckAt") is { } nextText &&
                    DateTimeOffset.TryParse(nextText, CultureInfo.InvariantCulture, DateTimeStyles.None, out var next) && next > DateTimeOffset.UtcNow + DueSlack &&
                    next <= DateTimeOffset.UtcNow + TimeSpan.FromHours(1) + DueSlack)
                {
                    preserve = true;
                    result = previous.Value.Text("state") switch { "failed" => 1, "pending" => 2, _ => 0 };
                    services.AppendHistory(new MaintenanceReceipt
                    {
                        ManagerVersion = services.ManagerVersion, State = "skipped", DurationMs = clock.ElapsedMilliseconds,
                        Message = $"Not due (process {Environment.ProcessId}): the next check is at {nextText}; the last receipt ({previous.Value.Text("state") ?? "unknown"}) is kept. Exit code {result}. {ended}".TrimEnd(),
                    }.ToHistoryLine(null));
                    return result.Value;
                }
                RemoveLeftovers(root);
                Directory.CreateDirectory(work);
                // This run holds the lock, so a receipt still "checking" is a run stopped before its end (the task's
                // time limit, a sign-out, a shutdown): said as such until this run's own outcome replaces it.
                // Not when the engine this one replaced handed the cycle over (it names this version): that is one run.
                if (previous?.Text("state") == "checking" && !(current && previous.Value.Text("handover") == services.ManagerVersion))
                    resumed = $"The previous run (started {previous.Value.Text("checked_at") ?? "at an unknown time"}) was interrupted before its end; this run resumed it.";
                resumed ??= ended;
                if (resumed is not null) state.Message = $"{state.Message} {resumed}";
                services.WriteStatus(state);
                string tag, version;
                if (services.TestRelease is { } test)
                {
                    // Tests only: the release being checked, from its local catalogue and engine folder, verified by
                    // SHA-256 against this engine; never replaced by, nor compared with, the published release.
                    tag = services.TestReleaseTag(test);
                    version = tag[1..];
                    state.Latest = version;
                    state.Catalogue = tag;
                }
                else if (current)
                {
                    // Explicit qualification of this build: published products only, no self-replacement and no
                    // downgrade or durable copy of a development engine.
                    tag = await services.LatestTagAsync("NexusSystem", cancel).ConfigureAwait(false);
                    if (!ReleaseRules.StableTag().IsMatch(tag)) throw new InvalidDataException("Invalid published catalogue version.");
                    version = tag[1..];
                    state.Latest = version;
                    state.Catalogue = tag;
                }
                else
                {
                    var published = await services.Clock.MeasureAsync("engine release", () => services.PublishedEngineAsync(cancel)).ConfigureAwait(false);
                    (tag, version) = (published.Tag, published.Version);
                    state.Latest = version;
                    state.Catalogue = tag;
                    if (ReleaseRules.Number(version) < ReleaseRules.Number(services.ManagerVersion))
                    {
                        state.State = "pending";
                        state.Message = "This manager is newer than the published release; no downgrade or development payload was propagated.";
                        result = 2;
                        return 2;
                    }
                    own = services.ManagerSha256();
                    // One that did not run here waits a day: this engine keeps maintaining the products meanwhile.
                    refusedNow = !force && state.Refused is { } refused && refused.Sha256 == published.Sha256 &&
                        DateTimeOffset.UtcNow - refused.At is var since && since >= TimeSpan.Zero && since < EngineRetryInterval;
                    if (!refusedNow) state.Refused = null;
                    if (!refusedNow && !published.Sha256.Equals(own, StringComparison.OrdinalIgnoreCase))
                    {
                        // The published engine takes over after this run releases the lock.
                        try
                        {
                            bootstrap = await services.Clock.MeasureAsync("engine update", () => services.InstallPublishedEngineAsync(published, work, cancel)).ConfigureAwait(false);
                            successor = published;
                            state.Handover = version;
                            state.Message = $"The published engine {version} replaced this one and takes over this cycle.";
                        }
                        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                        {
                            // Its file could not be written or put in place (an antivirus takes it at once): the products
                            // are maintained all the same. A failed download or provenance still fails the run.
                            services.Errors.Error($"Engine {services.ManagerVersion}: the published engine {version} could not be installed; {await PutBackAsync(own, published.Sha256, cancel).ConfigureAwait(false)}", error);
                            state.Refused = new RefusedEngine(version, published.Sha256, DateTimeOffset.UtcNow);
                            refusedNow = true;
                        }
                    }
                }
                if (bootstrap is null) await MaintainProductsAsync(state, previous, work, force, cancel).ConfigureAwait(false);
                if (refusedNow && state.Refused is { } waiting)
                {
                    if (state.State == "success") state.State = "pending";
                    state.Retryable = true;
                    state.Message = $"The published engine {waiting.Version} could not be installed or did not run on this PC ({waiting.At:O}); engine {services.ManagerVersion} stays and tries it again a day later. {state.Message}";
                }
                if (services.TestRelease is { } checkedRelease)
                    state.Message = $"Test release {state.Catalogue}: catalogue {checkedRelease.Catalog}, engine verified against {checkedRelease.Engines}. {state.Message}";
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                state.State = "failed";
                state.Retryable = true;
                state.Message = MaintenanceServices.Describe(error);
            }
        }
        finally
        {
            if (!preserve)
            {
                if (state.State == "checking" && bootstrap is null)
                {
                    // Cancelled before an outcome (a bootstrap's published engine writes its own): never left looking like a run in progress.
                    (state.State, state.Retryable) = ("failed", true);
                    state.Message = "The run was stopped before its end; the next cycle resumes it.";
                }
                if (resumed is not null && !state.Message.Contains(resumed, StringComparison.Ordinal)) state.Message = $"{state.Message} {resumed}";
                state.CheckedAt = DateTimeOffset.UtcNow;
                if (state.State == "failed") state.NextCheckAt = state.CheckedAt.AddMinutes(15);
                state.DurationMs = clock.ElapsedMilliseconds;
                state.Steps = services.Clock.AtLeast(1000);
                try { services.WriteStatus(state); }
                catch (Exception error) when (error is not OutOfMemoryException)
                {
                    // The receipt keeps the previous run's: said in errors.log and the history, and the run fails.
                    statusError = MaintenanceServices.Describe(error);
                    services.Errors.Error($"Engine {services.ManagerVersion}: the receipt {MaintenanceUpdates.StatusPath(Folders)} could not be written", error);
                }
                services.AppendHistory(state.ToHistoryLine(previous, statusError));
            }
            // Only this run's own folder is disposable. Never clean product payloads or runtime folders.
            if (Directory.Exists(work) && !File.GetAttributes(work).HasFlag(FileAttributes.ReparsePoint) &&
                Path.GetFullPath(work).StartsWith(Path.GetFullPath(root).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
            {
                try { Directory.Delete(work, recursive: true); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* next run's folder differs */ }
            }
            // Released empty: a name left in the lock is a run that ended without getting here.
            try { gate.SetLength(0); }
            catch (IOException) { /* the next run reads a name it then dates against the receipt */ }
            await gate.DisposeAsync().ConfigureAwait(false);
        }
        carriedOut = bootstrap is null;
        if (bootstrap is not null) return await HandOverAsync(bootstrap, successor!, own, mode, force, lockPath, cancel).ConfigureAwait(false);
        if (statusError is not null) return 1;
        return result ?? state.State switch { "failed" => 1, "pending" => 2, _ => 0 };
    }

    /// <summary>
    /// What runs ended before their own cleaning left (killed, the PC shut down): their work folders and the engine copies
    /// that never took their place. Their names carry a process id, so nothing else would ever remove them. Under the lock:
    /// no other run is at work.
    /// </summary>
    static void RemoveLeftovers(string root)
    {
        foreach (var folder in Directory.EnumerateDirectories(root, "run-*").ToList())
        {
            try
            {
                if (!File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint)) Directory.Delete(folder, recursive: true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* held: next time */ }
        }
        foreach (var copy in Directory.EnumerateFiles(root, MaintenanceServices.EngineName + ".*.tmp").ToList())
        {
            // An installation (get-nexus.ps1, the app) copies without the lock: only one left for a day is an orphan.
            try { if (DateTime.UtcNow - File.GetLastWriteTimeUtc(copy) > TimeSpan.FromDays(1)) File.Delete(copy); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* held: next time */ }
        }
    }

    /// <summary>
    /// The published engine runs this cycle. One that Windows does not start (an antivirus blocked or removed it, as
    /// NexusRelay 1.18.1 on 2026-11-30) or that ends without one of the engine's exit codes (a crash) is replaced by
    /// this one again: otherwise the task would keep starting a dead file, and no later release could repair it.
    /// </summary>
    async Task<int> HandOverAsync(string engine, PublishedFile successor, string own, string mode, bool force, string lockPath, CancellationToken cancel)
    {
        string reason;
        try
        {
            var code = await services.RunEngineAsync(engine, force ? ["--current", "--force"] : ["--current"], cancel).ConfigureAwait(false);
            // Its own verdicts, or ended by Windows or the user (sign-out, shutdown, Ctrl+C): not a crash.
            if (code is 0 or 1 or 2 or 0x40010004 or unchecked((int)0xC000013A)) return code;
            reason = $"it ended with exit code {code} (0x{code:X8})";
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or TimeoutException)
        {
            reason = MaintenanceServices.Describe(error);
        }
        // The lock first: a run that holds it is a live engine, installed meanwhile, and nothing is dead then.
        // Asked a few times: a backup or an antivirus reading that small file for an instant is not a live engine.
        FileStream? gate = null;
        for (var attempt = 1; gate is null && attempt <= 5; attempt++)
        {
            if (attempt > 1) await Task.Delay(services.RestorePause, cancel).ConfigureAwait(false);
            try { gate = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* asked again, then a live engine */ }
        }
        if (gate is null)
        {
            services.Errors.Info($"Engine {services.ManagerVersion}: the published engine {successor.Version} did not run: {reason}; {LockHolder(lockPath)} is at work, nothing was replaced.");
            return 1;
        }
        await using (gate.ConfigureAwait(false))
        {
            var state = new MaintenanceReceipt
            {
                ManagerVersion = services.ManagerVersion, Mode = mode, State = "failed", Retryable = true, DurationMs = 0,
                Latest = successor.Version, Catalogue = successor.Tag, NextCheckAt = DateTimeOffset.UtcNow.AddMinutes(15),
                Refused = new RefusedEngine(successor.Version, successor.Sha256, DateTimeOffset.UtcNow),
                Message = $"The published engine {successor.Version} did not run: {reason}; {await PutBackAsync(own, successor.Sha256, cancel).ConfigureAwait(false)}.",
            };
            services.Errors.Info($"Engine {services.ManagerVersion}: {state.Message}");
            try
            {
                services.WriteStatus(state);
                gate.SetLength(0);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { /* said in the history and errors.log */ }
            services.AppendHistory(state.ToHistoryLine(null));
        }
        return 1;
    }

    /// <summary>
    /// This engine back at the path the task starts, and what came of it. This process is the last one able to do it, so
    /// it insists for three minutes while an antivirus still holds the blocked file.
    /// </summary>
    async Task<string> PutBackAsync(string own, string failed, CancellationToken cancel)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return services.RestoreEngine(own, failed) ? $"engine {services.ManagerVersion} was put back" : $"engine {services.ManagerVersion} could not be put back: no copy of it is left";
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                if (attempt == 36) return $"engine {services.ManagerVersion} could not be put back ({MaintenanceServices.Describe(error)})";
                await Task.Delay(services.RestorePause, cancel).ConfigureAwait(false);
            }
        }
    }

    static RefusedEngine? RefusedBefore(JsonElement? previous) =>
        previous?.Item("refusedEngine") is { ValueKind: JsonValueKind.Object } refused && refused.Text("version") is { } version &&
        refused.Text("sha256") is { } sha256 && When(refused.Text("at")) is { } at ? new RefusedEngine(version, sha256, at) : null;

    /// <summary>The run holding maintenance.lock, as it wrote itself there: engine, process, mode and start.</summary>
    public static string LockHolder(string lockPath)
    {
        try
        {
            using var stream = new FileStream(lockPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);
            using var holder = JsonDocument.Parse(reader.ReadToEnd());
            return Holder(holder.RootElement);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            // An engine older than 1.12.9 holds the lock unreadable and does not name itself.
            return "another run (an engine that does not name itself)";
        }
    }

    static string Holder(JsonElement run) =>
        $"the {run.Text("mode") ?? "unnamed"} run of engine {run.Text("engine") ?? "?"} (process {run.Item("pid")?.ToString() ?? "?"}, started {run.Text("startedAt") ?? "?"})";

    static DateTimeOffset? When(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var when) ? when : null;

    /// <summary>An hourly start this close to nextCheckAt is due: the task and the receipt's clock differ by the engine's start.</summary>
    internal static readonly TimeSpan DueSlack = TimeSpan.FromMinutes(5);

    /// <summary>A NexusBrowser activation the installer deferred is retried at most this often while what blocks it stays the same.</summary>
    internal static readonly TimeSpan ActivationRetryInterval = TimeSpan.FromHours(3);

    /// <summary>A published engine that did not run here is tried again after this long (an antivirus verdict gets corrected).</summary>
    internal static readonly TimeSpan EngineRetryInterval = TimeSpan.FromDays(1);

    /// <summary>The catalogue plugins are refreshed through the AI apps at least this often, even with nothing new.</summary>
    internal static readonly TimeSpan PluginRefreshInterval = TimeSpan.FromDays(1);

    /// <summary>
    /// Whether an hourly run may leave the AI apps' command lines alone: the public catalogue is the one of the last
    /// refresh, less than a day ago, that refresh kept no foreign catalogue, and the plugin files on disk are the
    /// published version. Until 1.12.19 every hourly run ran them all with nothing new: some 20 seconds, Codex's
    /// configuration rewritten, and every four hours or so Codex's whole remote catalogue (240 MB on 2026-12-21)
    /// downloaded again, two minutes more. A forced or current run always refreshes.
    /// </summary>
    bool PluginsUnchanged(MaintenanceReceipt state, MaintenanceProduct product, IReadOnlyList<MaintenanceRoute> active, JsonElement? old, string? stamp, string published)
    {
        if (!CatalogueAlreadyRead(state, old, stamp) || old is not { } row) return false;
        if (row.Item("profiles") is { ValueKind: JsonValueKind.Array } routes && routes.EnumerateArray().Any(r => r.Text("route") == "catalogue" && r.Text("state") == "kept")) return false;
        return services.PluginsCurrent(product, active, published);
    }

    /// <summary>An hourly run, and the public catalogue is the one this product's plugins were last refreshed from, less than a day ago.</summary>
    bool CatalogueAlreadyRead(MaintenanceReceipt state, JsonElement? old, string? stamp) =>
        state.Mode == "hourly" && services.TestRelease is null && stamp is not null && old is { } row && row.Text("pluginsCatalogue") == stamp &&
        When(row.Text("pluginsRefreshedAt")) is { } at && DateTimeOffset.UtcNow - at is var since && since >= TimeSpan.Zero && since < PluginRefreshInterval;

    /// <summary>What a deferred NexusBrowser activation waits on, as observed: unattested parts and the running versions.</summary>
    internal static string Blocker(LoadedEngines loaded) =>
        (loaded.Unknown ? "unattested;" : "") + string.Join(',', loaded.Running.Order(StringComparer.Ordinal));

    async Task MaintainProductsAsync(MaintenanceReceipt state, JsonElement? previous, string work, bool force, CancellationToken cancel)
    {
        var skip = LocalSettings.Read(Folders).Skip;
        var found = services.FindAiApps();
        // Read before any refresh: a catalogue that changes meanwhile differs from this stamp at the next run.
        var stamp = await services.Clock.MeasureAsync("catalogue check", () => services.CatalogueStampAsync(cancel)).ConfigureAwait(false);
        JsonElement? Before(string key) => previous?.Item("products") is { ValueKind: JsonValueKind.Array } rows &&
            rows.EnumerateArray().FirstOrDefault(r => r.Text("key") == key) is { ValueKind: JsonValueKind.Object } row ? row : null;
        foreach (var product in MaintenanceProduct.All.Where(p => !skip.Contains(p.Key)))
        {
            if (product.InstallerOnly)
            {
                // NexusKeypad, NexusAndroid, NexusRelay, NexusFree: when a newer release
                // exists, its published installer, unattended (NEXUS_PACK), replaces the engine and refreshes the AI
                // connections it owns. The catalogue plugins are the AI apps' own: refreshed below when they are late.
                string? installedOnly;
                try { installedOnly = services.InstalledVersion(product); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    // Being replaced right now (NexusKeypad's installer run by hand): it stops this product alone.
                    state.Products.Add(new MaintenanceRow { Key = product.Key, State = "failed", Message = MaintenanceServices.Describe(error) });
                    services.WriteStatus(state);
                    continue;
                }
                if (installedOnly is null)
                {
                    // Not installed, unless the product's own record names an engine that is no longer there: said,
                    // never dropped from the receipt as if the product had never been installed.
                    if (services.MissingEngine(product) is { } lost)
                    {
                        state.Products.Add(new MaintenanceRow
                        {
                            Key = product.Key, State = "failed",
                            Message = $"The installed engine is missing or unreadable: {lost}. It was removed or blocked after its installation (an antivirus quarantine does this); nothing was reinstalled. Run the product's installer once the cause is known.",
                        });
                        services.WriteStatus(state);
                    }
                    continue;
                }
                var (every, unread) = ReadProfiles(product, found, skip);
                var simple = new MaintenanceRow { Key = product.Key, InstalledVersion = installedOnly, Profiles = every };
                try
                {
                    var tag = await services.Clock.MeasureAsync("release checks", () => services.LatestTagAsync(product.Repository, cancel)).ConfigureAwait(false);
                    if (!ReleaseRules.StableTag().IsMatch(tag)) throw new InvalidDataException("Invalid published version.");
                    var published = ReleaseRules.TagVersion(tag);
                    simple.PublishedVersion = published;
                    if (ReleaseRules.Number(published) > ReleaseRules.Number(installedOnly))
                    {
                        var release = await services.PublishedInstallerAsync(product.Repository, work, cancel).ConfigureAwait(false);
                        if (release.Tag != tag) throw new InvalidOperationException("Release changed while preparing the update; retry on the next cycle.");
                        // Its own AI apps only, none included: without a list, the installer configures every one it finds.
                        // One that cannot be read is not in it and is said below: the engine is updated all the same, and that
                        // app gets its own files with the next version.
                        var configured = every.Where(r => r.State is not ("missing" or "disabled")).Select(r => r.Key);
                        installedOnly = await RunInstallerAsync(state, product, simple, release.Path, [], published, string.Join(',', configured), cancel).ConfigureAwait(false);
                        var (after, unreadAfter) = ReadProfiles(product, found, skip);  // as the installer left them
                        every.Clear();
                        every.AddRange(after);
                        foreach (var (ai, why) in unreadAfter) unread.TryAdd(ai, why);
                    }
                    simple.State = "success";
                    simple.Message = Installed;
                    if (product.Key == "keypad") CheckKeypadLoad(simple, installedOnly);
                    else services.WriteProductStatus(product.Key, installedOnly, simple.PublishedVersion);
                    // 2026-12-21: NexusRelay 1.21.0 was installed and reported as such while Claude Code kept the hooks of
                    // its 1.20.2 plugin until one of its own next starts. Read from disk: nothing runs when they match,
                    // except in a forced run.
                    var routes = every.Where(r => r.Route == "catalogue").ToList();
                    var before = Before(product.Key);
                    if (routes.Count == 0 || (!force && services.PluginsCurrent(product, routes, published))) { /* nothing late */ }
                    else if (CatalogueAlreadyRead(state, before, stamp) && before?.Text("state") != "failed")
                    {
                        // This very catalogue already left the plugin late (not pinned yet, or the user's own): the AI apps'
                        // command lines would bring nothing more, and Codex downloads its whole remote catalogue for them.
                        (simple.PluginsRefreshedAt, simple.PluginsCatalogue) = (When(before!.Value.Text("pluginsRefreshedAt")), stamp);
                        // Only what was said of the plugin: whether Logi Options+ loaded NexusKeypad was just read again.
                        if (before.Value.Text("state") == "pending" && before.Value.Text("message") is { } said && said.IndexOf(LatePlugin, StringComparison.Ordinal) is >= 0 and var at)
                            SayLate(simple, said[at..]);
                    }
                    else
                    {
                        await services.MaintainPluginsAsync(product, routes, force ? null : published, cancel).ConfigureAwait(false);
                        var late = routes.Where(r => r.State != "kept" &&
                            (!Version.TryParse(r.PluginVersion, out var plugin) || plugin < ReleaseRules.Number(published))).ToList();
                        if (late.Count > 0)
                        {
                            SayLate(simple, $"{LatePlugin}{string.Join(", ", late.Select(r => $"{r.Key} still has plugin {r.PluginVersion ?? "none"}"))}: " +
                                "the published catalogue has not supplied this product version yet; retried as soon as it changes.");
                        }
                        // Kept only while something stays late: files that disappear later are refreshed at once.
                        if (late.Count > 0 || routes.Any(r => r.State == "kept"))
                            (simple.PluginsRefreshedAt, simple.PluginsCatalogue) = (DateTimeOffset.UtcNow, stamp);
                    }
                }
                catch (Exception error) when (error is not OperationCanceledException)
                {
                    // The approval NexusKeypad waits for stays said: a plugin that failed does not replace it.
                    simple.Message = simple is { State: "pending", ActivationPending: true } ? $"{simple.Message} {MaintenanceServices.Describe(error)}" : MaintenanceServices.Describe(error);
                    simple.State = "failed";
                }
                SayUnread(simple, unread);
                state.Products.Add(simple);
                services.WriteStatus(state);
                continue;
            }

            string? installed = null;
            List<MaintenanceRoute> profiles, active;
            Dictionary<string, string> unreadable;
            try
            {
                installed = services.InstalledVersion(product);
                (profiles, unreadable) = ReadProfiles(product, found, skip);
                active = profiles.Where(p => p.Route is not null and not "custom").ToList();
                // The other AI apps are maintained without the one that cannot be read; alone, it may be the only one in use.
                if (unreadable.Count > 0 && active.Count == 0) throw new InvalidOperationException(string.Join(' ', unreadable.Values));
            }
            catch (Exception error) when (error is InvalidOperationException or IOException or UnauthorizedAccessException or JsonException)
            {
                // Nothing is inferred from what cannot be read, but it stops this product alone: the next ones may not use it.
                if (installed is null && error is InvalidOperationException && !services.HasInstallationRecord(product))
                {
                    // No trace of an installation: nothing to maintain, but what could not be read is said.
                    services.Errors.Info($"Engine {services.ManagerVersion}: {product.Name} is not installed; {error.Message}");
                    continue;
                }
                state.Products.Add(new MaintenanceRow { Key = product.Key, State = "failed", InstalledVersion = installed, Message = MaintenanceServices.Describe(error) });
                services.WriteStatus(state);
                continue;
            }
            if (installed is null && active.Count == 0) continue;
            var row = new MaintenanceRow { Key = product.Key, InstalledVersion = installed, Profiles = profiles };
            try
            {
                if (active.Count == 0)
                {
                    row.State = "kept";
                    row.Message = "No active owned route; disabled and custom routes were preserved.";
                }
                else
                {
                    var tag = await services.Clock.MeasureAsync("release checks", () => services.LatestTagAsync(product.Repository, cancel)).ConfigureAwait(false);
                    if (!ReleaseRules.StableTag().IsMatch(tag)) throw new InvalidDataException("Invalid published version.");
                    var published = ReleaseRules.TagVersion(tag);
                    row.PublishedVersion = published;
                    var source = services.InstallationSource(product);
                    // UpdateOnly is a qualified release contract, never sent to older installers.
                    var minimum = product.Key switch { "windows" => "3.9.5", "browser" => "2.33.5", _ => null };
                    if (minimum is null)
                    {
                        row.State = "unsupported";
                        row.Message = "This product owns its update protocol; automatic installer migration is not qualified.";
                    }
                    else if (installed is null) row.Message = "The existing installation could not be verified; no fresh installation was attempted.";
                    else if (source == "release" && ReleaseRules.Number(published) < ReleaseRules.Number(minimum))
                        row.Message = "The published installer does not yet support preserving existing routes during maintenance.";
                    else
                    {
                        var targets = string.Join(',', active.Select(p => p.Key));
                        var retry = false;
                        var before = Before(product.Key);
                        if (product.Key == "browser" && before is { } old &&
                            old.Item("retryable")?.ValueKind == JsonValueKind.True)
                        {
                            // A deferred Browser switch is retried when what blocked it changed (a bridge or daemon
                            // restarted, the extension connected), otherwise at most every ActivationRetryInterval: until
                            // 2026-12-18 its installer ran again at every hourly run with nothing changed (122 runs).
                            // Nothing left to activate (it activated on its own): no installer at all.
                            var observed = services.LoadedVersions(product);
                            row.RetriedAt = When(old.Text("retriedAt"));
                            row.Blocker = Blocker(observed);
                            retry = (observed.Unknown || observed.Versions.Any(v => v != installed)) &&
                                (row.RetriedAt is not { } last || DateTimeOffset.UtcNow - last >= ActivationRetryInterval || row.Blocker != old.Text("blocker"));
                        }
                        var profileRefresh = active.Any(p => p.Key == "antigravity" && p.PluginVersion != published);
                        // A plain open AI connection is not a reason to reinstall Windows.
                        if (source == "release" && (ReleaseRules.Number(published) > ReleaseRules.Number(installed) || profileRefresh || retry))
                        {
                            row.RetriedAt = DateTimeOffset.UtcNow;
                            var release = await services.PublishedInstallerAsync(product.Repository, work, cancel).ConfigureAwait(false);
                            if (release.Tag != tag) throw new InvalidOperationException("Release changed while preparing the update; retry on the next cycle.");
                            List<string> parameters = ["UpdateOnly"], arguments = ["-UpdateOnly"];
                            if (product.Key == "windows" && active.Any(p => p.Key == "antigravity"))
                            {
                                parameters.Add("RefreshExistingProfiles");
                                arguments.Add("-RefreshExistingProfiles");
                            }
                            services.CheckInstallerContract(release.Path, parameters);
                            CheckOfficialEnvironment(product.Key);
                            installed = await RunInstallerAsync(state, product, row, release.Path, arguments, published, targets, cancel).ConfigureAwait(false);
                        }
                        if (PluginsUnchanged(state, product, active, before, stamp, published))
                            row.PluginsRefreshedAt = When(before!.Value.Text("pluginsRefreshedAt"));
                        else
                        {
                            await services.MaintainPluginsAsync(product, active, force ? null : published, cancel).ConfigureAwait(false);
                            row.PluginsRefreshedAt = DateTimeOffset.UtcNow;
                        }
                        row.PluginsCatalogue = stamp;
                        // A catalogue from another source (a local folder, another repository) is the user's: kept,
                        // reported, neither refreshed nor attested.
                        var keptCatalogues = active.Where(p => p.State == "kept").ToList();
                        foreach (var route in active.Where(p => p.Route == "catalogue" && p.State != "kept"))
                        {
                            if (route.PluginVersion is null || !Version.TryParse(route.PluginVersion, out var plugin) || plugin < ReleaseRules.Number(published))
                            {
                                route.State = "pending";
                                route.ActivationPending = true;
                                route.Reason = "The published catalogue has not supplied this product version yet; distribution remains pending.";
                            }
                        }
                        foreach (var route in active.Where(p => p.Key == "antigravity"))
                        {
                            route.PluginVersion = Profile(product, "antigravity").PluginVersion;
                            if (source == "release" && route.PluginVersion != published)
                                throw new InvalidOperationException("The existing Antigravity plugin has not reached the published version.");
                            if (source != "release")
                                route.Reason = "The existing product-owned Antigravity plugin is preserved; this host has no Nexus public catalogue route.";
                        }
                        var loaded = services.Clock.Measure($"observe {product.Key}", () => services.LoadedVersions(product));
                        row.LoadedVersions = [.. loaded.Running];
                        row.Blocker = Blocker(loaded);
                        foreach (var route in active)
                        {
                            if (product.Key == "browser")
                            {
                                if (!route.ActivationPending)
                                {
                                    route.State = "unknown";
                                    route.Reason = "The shared daemon, bridge and extension are observed separately; this does not attest an individual chat guide.";
                                }
                                continue;
                            }
                            if (route.ActivationPending || keptCatalogues.Contains(route)) continue;
                            var agent = route.Key switch { "claude-code" => "claude", "codex" => "codex", "antigravity" => "antigravity", _ => null };
                            var connections = loaded.Agents.Where(a => a.Agent == agent).ToList();
                            if (connections.Count > 0 && connections.All(c => string.Equals(c.Version, installed, StringComparison.OrdinalIgnoreCase)))
                            {
                                route.State = "runtime-verified";
                                route.Reason = "The host owns a matching running engine; guide loading in existing chats remains unknown.";
                            }
                            else if (connections.Count == 0)
                            {
                                // No engine runs under this AI app: no session keeps an older one, so nothing waits for a
                                // reload; its next start loads the installed files. Until 2026-12-13 this was "pending"
                                // at every run while NexusWindows was simply not used (from 2026-12-02).
                                route.State = "unknown";
                                route.Reason = "No engine runs under this AI app; its next start loads the installed version.";
                            }
                            else if (connections.All(c => c.Version is { } version && ReleaseRules.Number(version) <= ReleaseRules.Number(installed!)))
                            {
                                // Conversations opened before the update keep their attested older engine until their
                                // AI app restarts them: the normal case after every update, not a fault to act on.
                                route.State = "installed-in-use";
                                route.Reason = $"Installed; {InUse(connections, installed!)}: the installed version applies when they restart.";
                            }
                            else
                            {
                                route.ActivationPending = true;
                                route.State = "pending";
                                route.Reason = "No matching host-owned engine attestation; the existing session is preserved.";
                            }
                        }
                        var browserRetry = source == "release" && product.Key == "browser";
                        // NexusBrowser's daemon, bridge and extension are shared by every conversation: an older one is a real wait.
                        var older = product.Key == "browser" ? [] : loaded.Agents.Where(a => a.Version is { } v && ReleaseRules.Number(v) < ReleaseRules.Number(installed!)).ToList();
                        if (loaded.Unknown || loaded.Versions.Any(v => ReleaseRules.Number(v) > ReleaseRules.Number(installed!) ||
                            ReleaseRules.Number(v) < ReleaseRules.Number(installed!) && !older.Any(a => a.Version == v)))
                        {
                            // Only what is not known stays pending: an unattested engine, one newer than the installed
                            // release, or an older version no AI app's connection accounts for (NexusBrowser's shared parts).
                            (row.State, row.ActivationPending, row.Retryable) = ("pending", true, browserRetry);
                            row.Message = "Installed; an older or unattested running connection is preserved until its safe reload.";
                        }
                        else if (older.Count > 0)
                        {
                            // 2026-12-18: this case was "pending" too, and the AIs took a normal wait for a fault.
                            row.State = "installed-in-use";
                            row.Message = $"Published version installed; {InUse(older, installed!)}: the installed version applies when they restart. Nothing to do.";
                        }
                        else if (loaded.Versions.Count == 0)
                        {
                            // Nothing runs, so nothing older is kept running: the next start loads the installed files.
                            row.State = "success";
                            row.Message = "Published version installed; no running connection, the next one loads it.";
                        }
                        else
                        {
                            row.State = "success";
                            row.Message = "Published version installed; observed running engine versions match. Guide loading in existing chats is not attested.";
                        }
                        if (loaded.Absent is { } absent && row.State == "success") row.Message += $" {absent}";
                        if (active.Any(p => p.ActivationPending))
                        {
                            row.ActivationPending = true;
                            if (row.State is "success" or "installed-in-use") row.State = "pending";
                        }
                        foreach (var route in keptCatalogues) row.Message += $" {route.Key}: {route.Reason}";
                        if (source == "repository")
                        {
                            if (row.State == "success") row.State = "kept";
                            row.Message = "Repository engine preserved; only public catalogue plugins are maintained. " +
                                row.Message.Replace("Published version installed; ", "", StringComparison.Ordinal);
                        }
                        else if (source == "unknown")
                        {
                            (row.State, row.Retryable) = ("pending", false);
                            row.Message = "Installation provenance is unknown; no product installer was run. " +
                                row.Message.Replace("Published version installed; ", "", StringComparison.Ordinal);
                        }
                    }
                }
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                row.State = "failed";
                row.Message = MaintenanceServices.Describe(error);
            }
            SayUnread(row, unreadable);
            state.Products.Add(row);
            services.WriteStatus(state);
        }
        state.ActivationPending = state.Products.Any(r => r.ActivationPending);
        state.Retryable = state.Products.Any(r => r.Retryable);
        state.State = state.Products.Any(r => r.State == "failed") ? "failed" : state.Products.Any(r => r.State == "pending") ? "pending" : "success";
        state.Message = "Installed files and observed runtimes are reported separately; no AI process was stopped.";
    }

    /// <summary>The conversations that keep an older release, by AI app then version: "3 Claude conversations keep 3.20.13,
    /// 1 Antigravity conversation keeps 3.20.17".</summary>
    internal static string InUse(IEnumerable<LoadedConnection> connections, string installed) => string.Join(", ",
        connections.Where(c => c.Version is { } v && ReleaseRules.Number(v) < ReleaseRules.Number(installed))
            .GroupBy(c => (c.Agent, Version: c.Version!))
            .OrderBy(g => Array.IndexOf<string>(["claude", "codex", "antigravity"], g.Key.Agent)).ThenBy(g => ReleaseRules.Number(g.Key.Version))
            .Select(g => $"{g.Count()} {AgentName(g.Key.Agent)} conversation{(g.Count() > 1 ? "s keep" : " keeps")} {g.Key.Version}"));

    static string AgentName(string agent) => agent switch
    {
        "claude" => "Claude",
        "codex" => "Codex",
        "antigravity" => "Antigravity",
        _ => agent,
    };

    /// <summary>Runs a product's published installer, then checks the installed version. Its output is kept and indexed
    /// in the history either way; a failure also names it in the status row, a success renames it *.ok.log.</summary>
    async Task<string> RunInstallerAsync(MaintenanceReceipt state, MaintenanceProduct product, MaintenanceRow row, string file,
        IReadOnlyList<string> arguments, string published, string? targets, CancellationToken cancel)
    {
        var log = services.InstallerLogPath(product.Key);
        int code;
        try { code = await services.Clock.MeasureAsync($"install {product.Key}", () => services.RunInstallerAsync($"{product.Name} maintenance", file, arguments, log, targets, cancel)).ConfigureAwait(false); }
        catch
        {
            Failed(null);  // stopped or not started: its partial output is indexed too
            throw;
        }
        // NexusKeypad's installer (1.12.2) ends on 3 when its files are in place but Logi Options+ awaits the user's
        // approval: installed, and CheckKeypadLoad says what is missing.
        if (code != 0 && !(product.Key == "keypad" && code == MaintenanceServices.KeypadAwaitsApproval))
        {
            Failed(code);
            throw new InvalidOperationException($"The product update failed (installer exit code {code}). Installer output: {log}");
        }
        var installed = services.InstalledVersion(product);
        row.InstalledVersion = installed;
        if (installed is null || ReleaseRules.Number(installed) < ReleaseRules.Number(published))
        {
            Failed(code);
            throw new InvalidOperationException($"The installed version did not reach the published version. Installer output: {log}");
        }
        var kept = log[..^".log".Length] + ".ok.log";
        try { File.Move(log, kept, overwrite: true); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { kept = log; }
        state.Installers.Add(new InstallerRun(product.Key, code, true, kept));
        return installed;

        void Failed(int? exit)
        {
            row.Log = log;
            state.Installers.Add(new InstallerRun(product.Key, exit, false, log));
        }
    }

    /// <summary>
    /// NexusKeypad is current only once Logi Options+ loaded it: until then its row stays pending, at every run, without
    /// reinstalling anything (the versions are equal). Approving a plugin is the user's decision: said, never done here.
    /// </summary>
    void CheckKeypadLoad(MaintenanceRow row, string installed)
    {
        switch (services.KeypadLoad(installed))
        {
            case PluginLoad.Refused:
                (row.State, row.ActivationPending) = ("pending", true);
                row.Message = $"NexusKeypad {installed} is installed, but Logi Options+ keeps it off until the user approves it (it comes from outside the Logi Marketplace); " +
                    $"the keypad shows yellow triangles meanwhile. {MaintenanceServices.KeypadApprovalSteps}";
                break;
            case PluginLoad.Unconfirmed:
                (row.State, row.ActivationPending) = ("pending", true);
                row.Message = $"NexusKeypad {installed} is installed, but Logi Options+ is running and has not loaded it. Open Logi Options+ > MX Keypad to see what it asks for, or restart it.";
                break;
            case PluginLoad.NotRunning:
                row.Message += " Logi Options+ is not running or not installed: whether it loads this version is not known yet.";
                break;
        }
    }

    /// <summary>A development or test override of the product's own installer is never run unattended.</summary>
    static void CheckOfficialEnvironment(string product)
    {
        var prefix = product switch { "windows" => "NEXUS_WINDOWS_", "browser" => "NEXUS_BROWSER_", _ => null };
        if (prefix is null) return;
        foreach (var suffix in new[] { "SOURCE", "TAG", "ROOT", "PROFILE" })
        {
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(prefix + suffix)))
                throw new InvalidOperationException($"A {product} development/test override is set; unattended maintenance will not execute it.");
        }
    }

    /// <summary>The product's routes in the AI apps found here, and why each of the others could not be read.</summary>
    (List<MaintenanceRoute> Read, Dictionary<string, string> Unreadable) ReadProfiles(MaintenanceProduct product, IReadOnlyList<string> found, IReadOnlyList<string> skip)
    {
        var (read, unreadable) = (new List<MaintenanceRoute>(), new Dictionary<string, string>());
        foreach (var ai in found.Where(ai => product.Followed.Contains(ai) && !skip.Contains(ai)))
        {
            try { read.Add(ReadProfile(product, ai)); }
            catch (InvalidOperationException error) { unreadable[ai] = error.Message; }
        }
        return (read, unreadable);
    }

    const string Installed = "Published version installed.";
    const string LatePlugin = "Published version installed; ";

    /// <summary>A plugin still late, after what the row already waits for (NexusKeypad's approval).</summary>
    static void SayLate(MaintenanceRow row, string late) =>
        (row.State, row.ActivationPending, row.Message) = ("pending", true, row.Message == Installed ? late : $"{row.Message} {late}");

    /// <summary>An AI app that cannot be read fails the row, whatever was updated without it.</summary>
    static void SayUnread(MaintenanceRow row, Dictionary<string, string> unreadable)
    {
        if (unreadable.Count > 0) (row.State, row.Message) = ("failed", $"{string.Join(' ', unreadable.Values)} {row.Message}");
    }

    /// <summary><see cref="Profile"/>, a configuration that cannot be read being named: the AI app, then the cause.</summary>
    MaintenanceRoute ReadProfile(MaintenanceProduct product, string ai)
    {
        try { return Profile(product, ai); }
        catch (Exception error) when (error is JsonException or CodexTomlException or IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException($"{ai}: its configuration could not be read, so {product.Name} was not updated through it ({MaintenanceServices.Describe(error)}).", error);
        }
    }

    /// <summary>One AI app's route to a product: its declaration state, then whether the route is ours to maintain.</summary>
    public MaintenanceRoute Profile(MaintenanceProduct product, string ai)
    {
        if (product.Product.Server is null) return PluginOnly(product, ai);
        var declared = Declarations.Check(product.Product, ai, Folders);
        if (declared != DeclarationState.Declared)
        {
            return new MaintenanceRoute
            {
                Key = ai,
                State = declared switch { DeclarationState.Missing => "missing", DeclarationState.Disabled => "disabled", _ => "invalid" },
                Reason = "Existing user selection is preserved.",
            };
        }
        var server = product.Product.Server!;
        var plugin = Declarations.PluginName(product.Product) + "@" + Declarations.Marketplace;
        var token = services.Token();
        string route = "custom";
        string? version = null;
        switch (ai)
        {
            case "codex":
            {
                var text = File.ReadAllText(Folders.CodexConfig);
                if (CodexToml.ServerTables(text, server).Count > 0)
                {
                    if (CodexToml.IsOwnedServer(text, server, Folders)) route = "direct";
                }
                else if (CodexToml.PluginState(text, server, Declarations.Marketplace) == "enabled") route = "catalogue";
                break;
            }
            case "claude-code":
            {
                var settings = JsonFiles.Read(Folders.ClaudeSettings);
                var direct = JsonFiles.Read(Path.Combine(Folders.Home, ".claude.json"));
                if (direct?.Item("mcpServers")?.Item(server) is { } declaredServer)
                {
                    if (OwnedJsonRoute(product.Key, declaredServer, "claude", Folders, token)) route = "direct";
                }
                else if (settings?.Item("enabledPlugins")?.Item(plugin)?.ValueKind == JsonValueKind.True) route = "catalogue";
                version = ClaudePluginEntry(Folders, plugin)?.Text("version");
                break;
            }
            case "antigravity":
                foreach (var name in Declarations.AntigravityNames(product.Product))
                {
                    var folder = Path.Combine(Folders.AntigravityPlugins, name);
                    var manifest = JsonFiles.Read(Path.Combine(folder, "plugin.json"));
                    var config = JsonFiles.Read(Path.Combine(folder, "mcp_config.json"));
                    if (manifest is not null && config?.Item("mcpServers")?.Item(server) is { } owned &&
                        OwnedJsonRoute(product.Key, owned, "antigravity", Folders, token))
                    {
                        route = "product";
                        version = manifest.Value.Item("version")?.ToString();
                        break;
                    }
                }
                break;
            case "claude-desktop":
            {
                var owned = true;
                foreach (var folder in AiApps.DesktopConfigFolders(Folders))
                {
                    var config = JsonFiles.Read(Path.Combine(folder, "claude_desktop_config.json"));
                    if (config is null || !OwnedJsonRoute(product.Key, config.Value.Item("mcpServers")?.Item(server), "claude", Folders, token)) owned = false;
                }
                if (owned) route = "direct";
                break;
            }
        }
        var custom = route == "custom";
        return new MaintenanceRoute
        {
            Key = ai,
            State = custom ? "kept" : "unknown",
            Route = route,
            PluginVersion = version,
            Observed = true,
            Reason = custom ? "Custom declaration is preserved." : "Guide loading in an existing conversation is unknown; runtime activation is checked separately.",
        };
    }

    /// <summary>
    /// A product without a server (NexusKeypad): its route is this catalogue's plugin, or nothing of ours. Until
    /// 2026-12-29 its row had no route: "success" while Claude kept the 1.12.8 plugin beside the 1.12.9 keypad.
    /// </summary>
    MaintenanceRoute PluginOnly(MaintenanceProduct product, string ai)
    {
        var name = Declarations.PluginName(product.Product);
        var plugin = name + "@" + Declarations.Marketplace;
        string state;
        string? version = null;
        if (ai == "codex")
        {
            state = File.Exists(Folders.CodexConfig) ? CodexToml.PluginState(File.ReadAllText(Folders.CodexConfig), name, Declarations.Marketplace) : "missing";
        }
        else
        {
            state = JsonFiles.Read(Folders.ClaudeSettings)?.Item("enabledPlugins")?.Item(plugin)?.ValueKind switch
            {
                JsonValueKind.True => "enabled",
                null => "missing",
                _ => "disabled",
            };
            version = ClaudePluginEntry(Folders, plugin)?.Text("version");
        }
        return state == "enabled"
            ? new MaintenanceRoute { Key = ai, State = "unknown", Route = "catalogue", PluginVersion = version, Observed = true, Reason = "A conversation already open keeps the hooks it started with." }
            : new MaintenanceRoute { Key = ai, State = state == "unknown" ? "invalid" : state, Reason = "Existing user selection is preserved." };
    }

    /// <summary>The user-scope entry of a Claude Code plugin in installed_plugins.json, or null.</summary>
    public static JsonElement? ClaudePluginEntry(UserFolders folders, string plugin)
    {
        var entries = JsonFiles.Read(Path.Combine(folders.Home, ".claude", "plugins", "installed_plugins.json"))?.Item("plugins")?.Item(plugin);
        if (entries is not { } list) return null;
        var items = list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().ToList() : [list];
        return items.FirstOrDefault(e => e.Text("scope") == "user") is { ValueKind: JsonValueKind.Object } entry ? entry : null;
    }

    [GeneratedRegex("^(versions/[0-9a-f]{16}|app/engine|native)/NexusBrowser\\.exe$", RegexOptions.IgnoreCase)]
    private static partial Regex BrowserEngine();

    static readonly string[] JsonRouteKeys = ["type", "command", "args", "url", "headers", "disabled", "enabled", "startup_timeout_sec", "bearer_token_env_var"];

    /// <summary>
    /// A JSON MCP declaration (Claude Code, Claude Desktop, an Antigravity plugin) exactly as the product's installer
    /// writes it: its engine and arguments, or its local daemon. Anything else belongs to the user.
    /// </summary>
    public static bool OwnedJsonRoute(string product, JsonElement? declared, string agent, UserFolders folders, string? token)
    {
        if (declared is not { ValueKind: JsonValueKind.Object } server) return false;
        if (server.Item("disabled")?.ValueKind == JsonValueKind.True || server.Item("enabled")?.ValueKind == JsonValueKind.False) return false;
        var names = server.EnumerateObject().Select(p => p.Name).ToList();
        string Arguments() => server.Item("args") is { ValueKind: JsonValueKind.Array } args ? string.Join('|', args.EnumerateArray().Select(a => a.ToString())) : server.Item("args")?.ToString() ?? "";
        bool StdioType() => server.Text("type") is not { Length: > 0 } type || type.Equals("stdio", StringComparison.OrdinalIgnoreCase);
        if (product == "browser")
        {
            if (server.Text("command") is { Length: > 0 } command)
            {
                if (names.Any(n => n is not ("type" or "command" or "args" or "env")) || !StdioType()) return false;
                if (!Path.IsPathRooted(command)) return false;
                var engines = Path.GetFullPath(Path.Combine(folders.LocalAppData, "NexusBrowser")).TrimEnd('\\') + "\\";
                var full = Path.GetFullPath(command);
                if (!full.StartsWith(engines, StringComparison.OrdinalIgnoreCase)) return false;
                var env = server.Item("env");
                return BrowserEngine().IsMatch(full[engines.Length..].Replace('\\', '/')) && Arguments() == "--mcp" &&
                    env is { ValueKind: JsonValueKind.Object } variables && variables.EnumerateObject().Count() == 1 &&
                    string.Equals(variables.Text("NEXUS_BROWSER_AGENT"), agent, StringComparison.OrdinalIgnoreCase);
            }
            var urlKeys = names.Where(n => n is "url" or "serverUrl" or "httpUrl").ToList();
            var headers = server.Item("headers");
            var authorization = headers?.Text("Authorization") ?? "";
            var ownedHeader = authorization == "Bearer ${NEXUS_MCP_TOKEN}" || token is { Length: > 0 } && authorization == "Bearer " + token;
            return names.Count == 2 && urlKeys.Count == 1 && server.Text(urlKeys[0]) == $"http://127.0.0.1:16182/mcp?agent={agent}" &&
                headers is { ValueKind: JsonValueKind.Object } list && list.EnumerateObject().Count() == 1 && ownedHeader;
        }
        if (product == "windows")
        {
            if (names.Any(n => n is not ("type" or "command" or "args" or "env" or "disabled" or "enabled" or "startup_timeout_sec")) || !StdioType() ||
                server.Item("env") is { ValueKind: JsonValueKind.Object } env && env.EnumerateObject().Any()) return false;
            var stable = Path.Combine(folders.Home, ".nexus", "nexus-windows", "NexusWindows.exe");
            var command = Environment.ExpandEnvironmentVariables(server.Text("command") ?? "").Replace("${USERPROFILE}", folders.Home, StringComparison.Ordinal);
            return command.Equals(stable, StringComparison.OrdinalIgnoreCase) && Arguments() == $"--mcp|--agent|{agent}";
        }
        if (names.Any(n => !JsonRouteKeys.Contains(n))) return false;
        var port = product switch { "android" => 16180, "relay" => 16181, _ => 0 };
        if (port == 0) return false;
        return Uri.TryCreate(server.Text("url"), UriKind.Absolute, out var uri) && uri.Scheme == "http" && uri.Host == "127.0.0.1" &&
            uri.Port == port && uri.AbsolutePath == "/mcp" && (uri.Query.Length == 0 || uri.Query == $"?agent={agent}");
    }
}

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Windows.Management.Deployment;

namespace Nexus.Core;

/// <summary>
/// The public catalogue plugins of Claude Code and Codex, refreshed through each AI app's own signed command line
/// (they own their configuration), plus the approval of the Nexus plugins' new hook versions in Codex.
/// </summary>
public static partial class PluginMaintenance
{
    const string Catalog = "pironjulien/NexusSystem";

    /// <param name="published">The published version: Codex plugins whole at it are left in place. Null (a forced run): added again.</param>
    /// <param name="testCatalog">Tests only (--test-catalog): the local catalogue Codex may read in place.</param>
    /// <param name="run">What this run already refreshed: each AI app's catalogue once, not once per product.</param>
    public static void Refresh(MaintenanceProduct product, IReadOnlyList<MaintenanceRoute> routes, string? published, UserFolders folders, string? testCatalog = null,
        CatalogueRefresh? run = null, StepClock? clock = null)
    {
        run ??= new CatalogueRefresh();
        clock ??= new StepClock();
        var plugin = Declarations.PluginName(product.Product);
        var id = plugin + "@" + Declarations.Marketplace;
        foreach (var route in routes.Where(r => r.Route == "catalogue"))
        {
            if (route.Key == "codex")
            {
                var cli = CodexCli(folders) ?? throw new InvalidOperationException("The signed Codex CLI is unavailable; no configuration was replaced.");
                // Every Codex command that fails says why in errors.log (each attempt) and in the product's message.
                var log = new ErrorLog(MaintenanceUpdates.ErrorLogPath(folders));
                var codex = new CodexCommands(cli, text => log.Info($"{product.Key}: {text}"), arguments =>
                    clock.Measure(CodexCommands.Name(arguments), () => MaintenanceServices.Run(cli, arguments)));
                var (source, origin, failure) = run.Codex ?? CodexMarketplace(codex, folders, testCatalog, clock);
                if (source != CodexCatalogue.Failed) run.Codex = (source, origin, failure);
                if (source == CodexCatalogue.Other)
                {
                    // The user's own catalogue (a local folder, another repository): kept and reported, never failed.
                    route.State = "kept";
                    route.Reason = $"Codex's {Declarations.Marketplace} catalogue comes from {origin}, not the official repository: it is preserved and not refreshed by maintenance.";
                    continue;
                }
                if (source == CodexCatalogue.Failed) throw new InvalidOperationException($"Codex catalogue refresh failed ({failure}).");
                // A test release may change its files without changing its version: always added again.
                if (CodexPlugin(codex, plugin, source == CodexCatalogue.TestCatalog ? null : published, folders, clock, out var version) is { } problem) throw new InvalidOperationException($"Codex plugin refresh failed ({problem}).");
                // Read from the files just checked, never from `codex plugin list`: that command first downloads Codex's
                // whole remote catalogue when its three-hour copy is stale (129 s of a run on 2026-12-22).
                route.PluginVersion = version;
                route.Reason = "Plugin files verified; Codex conversations opened before an update keep their former connection, and their hooks may stop, until they are reopened.";
            }
            else if (route.Key == "claude-code")
            {
                var cli = AiApps.FindClaudeCli(folders) ?? throw new InvalidOperationException("The trusted Claude Code CLI is unavailable; plugin activation remains pending.");
                if (!run.Claude)
                {
                    var catalogue = clock.Measure("claude plugin marketplace update", () => MaintenanceServices.Run(cli, ["plugin", "marketplace", "update", Declarations.Marketplace]));
                    if (catalogue.Code != 0)
                        throw new InvalidOperationException($"Claude catalogue refresh failed ({MaintenanceServices.Explain(catalogue)}).");
                    run.Claude = true;
                }
                var update = clock.Measure("claude plugin update", () => MaintenanceServices.Run(cli, ["plugin", "update", id, "--scope", "user", "--json"]));
                if (update.Code != 0)
                    throw new InvalidOperationException($"Claude plugin update failed ({MaintenanceServices.Explain(update)}).");
                var entry = Maintainer.ClaudePluginEntry(folders, id);
                if (entry?.Text("installPath") is not { Length: > 0 } path || !File.Exists(Path.Combine(path, "skills", plugin, "SKILL.md")))
                    throw new InvalidOperationException("Claude did not return an installed guide; activation remains pending.");
                route.PluginVersion = entry.Value.Item("version")?.ToString();
                var settingsPath = folders.ClaudeSettings;
                if (File.Exists(settingsPath) && JsonNode.Parse(File.ReadAllText(settingsPath), null, new JsonDocumentOptions
                    { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }) is JsonObject settings &&
                    settings["extraKnownMarketplaces"]?[Declarations.Marketplace] is JsonObject marketplace && !marketplace.ContainsKey("autoUpdate"))
                {
                    marketplace["autoUpdate"] = true;
                    JsonWithBackup.Write(settingsPath, settings, folders);
                }
                route.Reason = "Plugin updated on disk; /reload-plugins or a new session activates it.";
            }
        }
    }

    /// <summary>
    /// Whether the plugin files of every catalogue route are already the published version, as each AI app recorded and
    /// cached them: nothing is run and nothing is written. The routes then carry that version.
    /// </summary>
    public static bool Current(MaintenanceProduct product, IReadOnlyList<MaintenanceRoute> routes, string published, UserFolders folders)
    {
        var plugin = Declarations.PluginName(product.Product);
        var catalogue = routes.Where(r => r.Route == "catalogue").ToList();
        foreach (var route in catalogue)
        {
            if (route.Key == "codex")
            {
                if (!CodexPluginAt(plugin, published, folders)) return false;
            }
            else if (route.Key == "claude-code")
            {
                var entry = Maintainer.ClaudePluginEntry(folders, plugin + "@" + Declarations.Marketplace);
                if (entry?.Item("version")?.ToString() != published || entry.Value.Text("installPath") is not { Length: > 0 } path ||
                    !File.Exists(Path.Combine(path, "skills", plugin, "SKILL.md"))) return false;
            }
            else return false;
        }
        foreach (var route in catalogue)
        {
            route.PluginVersion = published;
            route.Reason = "Plugin files verified on disk; the public catalogue has not changed since their last refresh.";
        }
        return true;
    }

    [GeneratedRegex(@"^(?:https://github\.com/|git@github\.com:|ssh://git@github\.com/)?pironjulien/NexusSystem(?:\.git)?/?$", RegexOptions.IgnoreCase)]
    private static partial Regex OfficialCatalog();

    /// <summary>Where Codex's Nexus catalogue comes from, as its own list reports it.</summary>
    public enum CodexCatalogue { Missing, Official, TestCatalog, Other, Failed }

    /// <summary>
    /// Classifies `codex plugin marketplace list --json`: no Nexus catalogue yet, the official repository (GitHub
    /// shorthand, HTTPS and SSH spell the same one), the test release's own local folder, or another source (the
    /// user's, kept). Several Nexus catalogues are ambiguous: none is replaced. Returns the source as Codex names it.
    /// </summary>
    public static (CodexCatalogue Source, string? Origin) ClassifyCodexCatalogue(JsonElement listed, string? testCatalog)
    {
        var existing = listed.Item("marketplaces") is { ValueKind: JsonValueKind.Array } all
            ? all.EnumerateArray().Where(m => m.Text("name") == Declarations.Marketplace).ToList() : [];
        if (existing.Count > 1) return (CodexCatalogue.Failed, null);
        if (existing.Count == 0) return (CodexCatalogue.Missing, null);
        var source = existing[0].Item("marketplaceSource");
        var root = existing[0].Text("root");
        var origin = source?.Text("source") ?? root ?? "an unreported source";
        if (source?.Text("sourceType") == "git" && OfficialCatalog().IsMatch(source.Value.Text("source") ?? "")) return (CodexCatalogue.Official, origin);
        if (testCatalog is not null && SameFolder(root, testCatalog)) return (CodexCatalogue.TestCatalog, origin);
        return (CodexCatalogue.Other, origin);
    }

    static bool SameFolder(string? folder, string expected)
    {
        if (string.IsNullOrEmpty(folder) || !Path.IsPathFullyQualified(folder)) return false;
        return string.Equals(Path.GetFullPath(folder).TrimEnd('\\', '/'), Path.GetFullPath(expected).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Codex's Nexus marketplace, added once from the official repository and upgraded. Another source is kept
    /// (Other); the test release's local catalogue is read in place by Codex, as get-nexus.ps1 leaves it.
    /// </summary>
    static (CodexCatalogue Source, string? Origin, string? Failure) CodexMarketplace(CodexCommands codex, UserFolders folders, string? testCatalog, StepClock clock)
    {
        string[] list = ["plugin", "marketplace", "list", "--json"];
        var run = codex.Run(list);
        if (run.Code != 0) return (CodexCatalogue.Failed, null, CodexCommands.Describe(list, run));
        using var listed = JsonDocument.Parse(run.Output);
        var (source, origin) = ClassifyCodexCatalogue(listed.RootElement, testCatalog);
        if (source == CodexCatalogue.Failed) return (source, origin, $"Codex lists several {Declarations.Marketplace} catalogues; none was replaced");
        if (source == CodexCatalogue.Other) return (source, origin, null);
        string[] add = ["plugin", "marketplace", "add", Catalog, "--json"];
        if (source == CodexCatalogue.Missing && codex.Run(add) is { Code: not 0 } added)
            return (CodexCatalogue.Failed, null, CodexCommands.Describe(add, added));
        string[] upgrade = ["plugin", "marketplace", "upgrade", Declarations.Marketplace, "--json"];
        if (source != CodexCatalogue.TestCatalog && codex.Run(upgrade) is { Code: not 0 } upgraded)
            return (CodexCatalogue.Failed, origin, CodexCommands.Describe(upgrade, upgraded));
        // The upgrade refreshes every installed plugin of this catalog (Relay and Keypad carry hooks): approve this
        // catalog's new hook versions here too. Codex asks once otherwise.
        TryApproveHooks(codex.Cli, null, folders, clock);
        return (source, origin, null);
    }

    /// <summary>
    /// The plugin added again through Codex and checked in its cache; null when done, else why not. Whole at the
    /// published version, it is not added: Codex would replace its folder under the conversations in progress.
    /// </summary>
    internal static string? CodexPlugin(CodexCommands codex, string name, string? published, UserFolders folders, StepClock clock, out string? version)
    {
        version = published;
        if (published is not null && CodexPluginAt(name, published, folders)) return null;
        version = null;
        var id = name + "@" + Declarations.Marketplace;
        string[] add = ["plugin", "add", id, "--json"];
        var run = codex.Run(add);
        if (run.Code != 0) return CodexCommands.Describe(add, run);
        if (CodexPluginAdded(id, run.Output, folders) is { } problem)
        {
            codex.Failed($"codex plugin add {id}: {problem}");
            return $"codex plugin add {id}: {problem}";
        }
        version = CodexPluginVersion(run.Output);
        TryApproveHooks(codex.Cli, id, folders, clock);
        return null;
    }

    /// <summary>The version in the manifest of the folder `codex plugin add --json` names, once CodexPluginAdded found nothing wrong.</summary>
    public static string? CodexPluginVersion(string output)
    {
        using var added = JsonDocument.Parse(output);
        return added.RootElement.Text("installedPath") is { Length: > 0 } path
            ? JsonFiles.Read(Path.Combine(path, ".codex-plugin", "plugin.json"))?.Text("version") : null;
    }

    /// <summary>What is wrong with `codex plugin add --json`'s answer and the files it names; null when all is right.</summary>
    public static string? CodexPluginAdded(string id, string output, UserFolders folders)
    {
        JsonElement root;
        try
        {
            using var parsed = JsonDocument.Parse(output);
            root = parsed.RootElement.Clone();
        }
        catch (JsonException)
        {
            return "its answer is not JSON";
        }
        if (root.Text("pluginId") != id) return $"it answered for {root.Text("pluginId") ?? "no plugin"}";
        if (root.Text("installedPath") is not { Length: > 0 } path) return "it named no installed folder";
        return CodexPluginProblem(id[..id.IndexOf('@', StringComparison.Ordinal)], path, folders);
    }

    static void TryApproveHooks(string cli, string? pluginId, UserFolders folders, StepClock clock)
    {
        try { clock.Measure("codex hooks approval", () => ApproveHooks(cli, pluginId, folders)); }
        catch (Exception error) when (error is InvalidOperationException or IOException or JsonException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            // Not approved in advance: Codex asks once.
        }
    }

    /// <summary>One of the plugin's cached versions holds its guide and server, and the plugin is enabled.</summary>
    public static bool CodexPluginInstalled(string name, UserFolders folders)
    {
        var cache = Path.Combine(Path.GetDirectoryName(folders.CodexConfig)!, "plugins", "cache", Declarations.Marketplace, name);
        return Directory.Exists(cache) && Directory.EnumerateDirectories(cache).Any(version => CodexPluginInstalled(name, version, folders));
    }

    /// <summary>NexusKeypad's plugin carries hooks and a guide, no server.</summary>
    static bool HasServer(string plugin) => !Products.All.Any(p => p.ClaudePlugin == plugin && p.Server is null);

    /// <summary>
    /// That very version of the plugin is in Codex's cache and enabled: its manifest says so, not only its folder's name, and the
    /// guide, server and hooks file it declares can be read. Anything else is for `codex plugin add` to repair.
    /// </summary>
    static bool CodexPluginAt(string name, string version, UserFolders folders)
    {
        var path = Path.Combine(Path.GetDirectoryName(folders.CodexConfig)!, "plugins", "cache", Declarations.Marketplace, name, version);
        try
        {
            if (!CodexPluginInstalled(name, path, folders) || JsonFiles.Read(Path.Combine(path, ".codex-plugin", "plugin.json")) is not { } manifest) return false;
            string Declared(string key) => Path.Combine(path, manifest.Text(key)!);
            return manifest.Text("version") == version && File.ReadAllText(Path.Combine(Declared("skills"), name, "SKILL.md")).Length > 0 &&
                (!HasServer(name) || JsonFiles.Read(Declared("mcpServers"))?.Item("mcpServers")?.Item(name) is { ValueKind: JsonValueKind.Object }) &&
                (manifest.Text("hooks") is null || JsonFiles.Read(Declared("hooks")) is not null);
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>The plugin is enabled in config.toml and its cached files hold the guide and server its manifest names.</summary>
    public static bool CodexPluginInstalled(string name, string installedPath, UserFolders folders) =>
        CodexPluginProblem(name, installedPath, folders) is null;

    /// <summary>Why the plugin is not installed and enabled as CodexPluginInstalled requires; null when it is.</summary>
    public static string? CodexPluginProblem(string name, string installedPath, UserFolders folders)
    {
        var config = folders.CodexConfig;
        if (!File.Exists(config)) return $"{config} does not exist";
        // This catalogue's plugin alone: NexusKeypad turns its own former connector off beside it.
        if (CodexToml.PluginState(File.ReadAllText(config), name, Declarations.Marketplace) is var state and not "enabled") return $"{config} has the plugin {state}, not enabled";
        var cache = Path.Combine(Path.GetDirectoryName(config)!, "plugins", "cache", Declarations.Marketplace, name);
        if (!Directory.Exists(installedPath)) return $"its folder {installedPath} does not exist";
        if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(installedPath).TrimEnd('\\')), Path.GetFullPath(cache), StringComparison.OrdinalIgnoreCase))
            return $"its folder {installedPath} is not in {cache}";
        var manifest = JsonFiles.Read(Path.Combine(installedPath, ".codex-plugin", "plugin.json"));
        if (manifest?.Text("name") != name || manifest.Value.Text("skills") is not { } skills || !skills.StartsWith("./", StringComparison.Ordinal) ||
            manifest.Value.Text("mcpServers") is var servers && HasServer(name) && servers?.StartsWith("./", StringComparison.Ordinal) != true)
            return $"{Path.Combine(installedPath, ".codex-plugin", "plugin.json")} does not name this plugin's guide and server";
        var guide = Path.GetFullPath(Path.Combine(installedPath, skills[2..], name, "SKILL.md"));
        if (!File.Exists(guide)) return $"its guide {guide} is missing";
        if (!HasServer(name)) return null;
        var server = Path.GetFullPath(Path.Combine(installedPath, servers![2..]));
        return File.Exists(server) ? null : $"its server declaration {server} is missing";
    }

    /// <summary>
    /// Codex asks again for every hook of a plugin whose files changed, so each Nexus update meant a new approval.
    /// Installing the product is that consent: the signed engine itself lists this plugin's hooks (without a plugin,
    /// those of every installed plugin of this catalog) and records their current hashes through its app server; other
    /// catalogs' plugins and disabled hooks are left alone.
    /// </summary>
    public static int ApproveHooks(string cli, string? pluginId, UserFolders folders)
    {
        var start = new ProcessStartInfo(cli, "app-server")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // Codex reads JSON lines: its standard input must start without a byte order mark.
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = new UTF8Encoding(false),
        };
        using var server = Process.Start(start) ?? throw new InvalidOperationException("Codex app-server did not start.");
        try
        {
            server.ErrorDataReceived += (_, _) => { };
            server.BeginErrorReadLine();
            server.StandardInput.NewLine = "\n";
            JsonElement Send(string method, JsonObject parameters)
            {
                var id = Guid.NewGuid().ToString("N");
                server.StandardInput.WriteLine(Compact(new JsonObject { ["id"] = id, ["method"] = method, ["params"] = parameters }));
                server.StandardInput.Flush();
                var deadline = DateTime.UtcNow.AddSeconds(30);
                while (true)
                {
                    var remaining = deadline - DateTime.UtcNow;
                    if (remaining <= TimeSpan.Zero) throw new TimeoutException($"no answer to {method}");
                    var read = server.StandardOutput.ReadLineAsync();
                    if (!read.Wait(remaining)) throw new TimeoutException($"no answer to {method}");
                    var line = read.Result ?? throw new InvalidOperationException($"Codex stopped before answering {method}");
                    using var reply = JsonDocument.Parse(line);
                    if (reply.RootElement.Item("id")?.ToString() != id) continue;
                    if (reply.RootElement.Item("error") is { ValueKind: JsonValueKind.Object } error)
                        throw new InvalidOperationException($"{method} refused: {error.Text("message")}");
                    return reply.RootElement.Item("result")?.Clone() ?? default;
                }
            }
            Send("initialize", new JsonObject { ["clientInfo"] = new JsonObject { ["name"] = "nexus-system", ["version"] = "1" } });
            server.StandardInput.WriteLine("{\"method\":\"initialized\"}");
            var listed = Send("hooks/list", new JsonObject { ["cwds"] = new JsonArray(folders.Home) });
            var trust = new JsonObject();
            if (listed.Item("data") is { ValueKind: JsonValueKind.Array } data)
            {
                foreach (var hook in data.EnumerateArray().SelectMany(d => d.Item("hooks") is { ValueKind: JsonValueKind.Array } hooks ? hooks.EnumerateArray() : []))
                {
                    var owner = hook.Text("pluginId") ?? "";
                    var ours = pluginId is not null ? owner == pluginId : owner.EndsWith("@" + Declarations.Marketplace, StringComparison.Ordinal);
                    if (ours && hook.Item("enabled")?.ValueKind == JsonValueKind.True && hook.Text("trustStatus") is "untrusted" or "modified" &&
                        hook.Text("currentHash") is { Length: > 0 } hash && hook.Text("key") is { } key)
                        trust[key] = new JsonObject { ["trusted_hash"] = hash };
                }
            }
            if (trust.Count > 0)
            {
                Send("config/batchWrite", new JsonObject
                {
                    ["edits"] = new JsonArray(new JsonObject { ["keyPath"] = "hooks.state", ["value"] = trust, ["mergeStrategy"] = "upsert" }),
                    ["reloadUserConfig"] = true,
                });
            }
            return trust.Count;
        }
        finally
        {
            // Stopped with the git commands it starts (its catalogues' remote checks), and waited for: the next Codex
            // command must not meet a process that still holds files of the Codex folder.
            if (!server.HasExited)
            {
                try { server.Kill(entireProcessTree: true); }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { /* already gone */ }
            }
            server.WaitForExit(5000);
        }
    }

    static string Compact(JsonNode node)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream)) node.WriteTo(writer);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>
    /// The signed Codex engine: on PATH (or in its npm package), the running desktop app's engine, the desktop's own
    /// bin folder, or the Store package. Never another download, nor an executable that OpenAI did not sign.
    /// </summary>
    public static string? CodexCli(UserFolders folders)
    {
        var candidates = new List<string>();
        foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Directory.Exists(folder)) continue;
            var engine = Path.Combine(folder, "codex.exe");
            if (File.Exists(engine)) candidates.Add(engine);
            var package = Path.Combine(folder, "node_modules", "@openai", "codex");
            // The package first: a PATH folder this account may not list (administrators only) must not stop the search.
            if (Directory.Exists(package) && Directory.EnumerateFiles(folder, "codex.*").Any())
                candidates.AddRange(Directory.EnumerateFiles(package, "codex.exe", SearchOption.AllDirectories));
        }
        try
        {
            foreach (var process in NativeProcesses.Read().Where(p => p.Name.Equals("codex.exe", StringComparison.OrdinalIgnoreCase) && p.ExecutablePath is not null))
            {
                var engine = Path.Combine(Path.GetDirectoryName(process.ExecutablePath!)!, "resources", "codex.exe");
                candidates.Add(File.Exists(engine) ? engine : process.ExecutablePath!);
            }
        }
        catch (System.ComponentModel.Win32Exception) { /* no process list: the other places */ }
        var desktop = Path.Combine(folders.LocalAppData, "OpenAI", "Codex", "bin");
        if (Directory.Exists(desktop))
            candidates.AddRange(new DirectoryInfo(desktop).EnumerateDirectories().OrderByDescending(d => d.LastWriteTime).Select(d => Path.Combine(d.FullName, "codex.exe")));
        try
        {
            candidates.AddRange(new PackageManager().FindPackagesForUser("").Where(p => p.Id.Name == "OpenAI.Codex")
                .Select(p => Path.Combine(p.InstalledPath, "app", "resources", "codex.exe")));
        }
        catch (Exception error) when (error is UnauthorizedAccessException or COMException or ArgumentException) { /* no Store package list */ }
        return candidates.Distinct(StringComparer.OrdinalIgnoreCase).FirstOrDefault(c => File.Exists(c) && Authenticode.IsSignedBy(c, "OpenAI OpCo, LLC"));
    }
}

/// <summary>The catalogues one maintenance run already refreshed: they serve every product, so once is enough.</summary>
public sealed class CatalogueRefresh
{
    public bool Claude { get; set; }
    public (PluginMaintenance.CodexCatalogue Source, string? Origin, string? Failure)? Codex { get; set; }
}

/// <summary>
/// Codex's own command line, run hidden. A command that fails is reported (exit code and Codex's own error line) to
/// <paramref name="failed"/>, each attempt. Codex sets a plugin's cache entry aside (a folder rename) before writing its
/// new files, and Windows refuses that rename while any process holds a file in it open: the Codex app reading the
/// plugin's guide or icons, an antivirus scanning it. Codex then stops with "failed to back up plugin cache entry:
/// Access is denied. (os error 5)" (seen twice on 2026-12-16, a pass later succeeding). Such a refusal is waited out:
/// the command is run again after 1, 2, 4 and 8 seconds before its failure stands.
/// </summary>
public sealed partial class CodexCommands(string cli, Action<string>? failed = null,
    Func<IReadOnlyList<string>, (int Code, string Output, string Error)>? run = null, Action<TimeSpan>? wait = null)
{
    public static readonly TimeSpan[] BusyWaits = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(8)];

    readonly Func<IReadOnlyList<string>, (int Code, string Output, string Error)> run = run ?? (arguments => MaintenanceServices.Run(cli, arguments));
    readonly Action<TimeSpan> wait = wait ?? Thread.Sleep;

    public string Cli { get; } = cli;

    public (int Code, string Output, string Error) Run(IReadOnlyList<string> arguments)
    {
        for (var attempt = 0; ; attempt++)
        {
            var result = run(arguments);
            if (result.Code == 0) return result;
            var busy = Busy(result) && attempt < BusyWaits.Length;
            Failed(Describe(arguments, result) + (busy ? $"; a file of the Codex folder is in use, attempt {attempt + 2} in {BusyWaits[attempt].TotalSeconds:0} s" : ""));
            if (!busy) return result;
            wait(BusyWaits[attempt]);
        }
    }

    /// <summary>A command as the history names it: its words, without its options nor the plugin or catalogue it acts on.</summary>
    public static string Name(IReadOnlyList<string> arguments) =>
        "codex " + string.Join(' ', arguments.Where(a => a[0] != '-' && !a.Contains('@') && !a.Contains('/') && a != Declarations.Marketplace));

    public void Failed(string text) => failed?.Invoke(text);

    /// <summary>Windows refused a file of the Codex folder because another process holds it (access denied, sharing violation).</summary>
    public static bool Busy((int Code, string Output, string Error) result) =>
        result.Code != 0 && BusyError().IsMatch(result.Error + "\n" + result.Output);

    /// <summary>
    /// "codex &lt;command&gt;: exit code N: &lt;cause&gt;". Codex prints "Error: &lt;context&gt;: &lt;cause&gt;" then the causes one by one:
    /// that first line says both what it was doing and why, so it is kept rather than the bare last cause.
    /// </summary>
    public static string Describe(IReadOnlyList<string> arguments, (int Code, string Output, string Error) result)
    {
        var command = "codex " + string.Join(' ', arguments.Where(a => a != "--json"));
        var error = result.Error.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith("Error:", StringComparison.Ordinal));
        if (error is null) return $"{command}: {MaintenanceServices.Explain(result)}";
        error = error["Error:".Length..].Trim();
        return $"{command}: exit code {result.Code}: {(error.Length > 300 ? error[..300] + "…" : error)}";
    }

    [GeneratedRegex(@"\(os error (?:5|32|33)\)")]
    private static partial Regex BusyError();
}

/// <summary>
/// A user's JSON file replaced whole and safely: a backup first (same access rules) under ~\.nexus\pack\backups, then
/// an adjacent flushed file renamed over it in one step (no delete/rename gap), keeping its access rules.
/// </summary>
public static partial class JsonWithBackup
{
    [LibraryImport("kernel32.dll", EntryPoint = "MoveFileExW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool MoveFileEx(string source, string destination, uint flags);

    public static void Write(string path, JsonNode value, UserFolders folders)
    {
        FileSecurity? access = null;
        if (File.Exists(path))
        {
            access = new FileInfo(path).GetAccessControl(AccessControlSections.Access);
            var backups = Path.Combine(folders.Nexus, "pack", "backups");
            Directory.CreateDirectory(backups);
            var backup = Path.Combine(backups, $"{Path.GetFileName(path)}.{Guid.NewGuid():N}");
            using (new FileStream(backup, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
            new FileInfo(backup).SetAccessControl(Copy(access));
            using var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var target = new FileStream(backup, FileMode.Open, FileAccess.Write, FileShare.None);
            source.CopyTo(target);
            target.Flush(flushToDisk: true);
        }
        else Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = $"{path}.nexus-{Guid.NewGuid():N}.tmp";
        try
        {
            using (new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
            if (access is not null) new FileInfo(temporary).SetAccessControl(Copy(access));
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })) value.WriteTo(writer);
            using (var file = new FileStream(temporary, FileMode.Open, FileAccess.Write, FileShare.None))
            {
                file.Write(stream.ToArray());
                file.Flush(flushToDisk: true);
            }
            // MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH, same volume: never a copy/delete fallback.
            if (!MoveFileEx(temporary, path, 0x1 | 0x8)) throw new IOException($"{path} was not replaced.", Marshal.GetLastPInvokeError());
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary); // never committed: this run's own temporary file
        }
    }

    static FileSecurity Copy(FileSecurity access)
    {
        var copy = new FileSecurity();
        copy.SetSecurityDescriptorBinaryForm(access.GetSecurityDescriptorBinaryForm(), AccessControlSections.Access);
        return copy;
    }
}

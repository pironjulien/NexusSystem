using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Nexus.Core;

/// <summary>
/// What the hourly maintenance does outside its own decisions: GitHub releases, product installers, AI app command
/// lines, running processes and its files. Each member is virtual so the tests run the real decisions on a throwaway
/// profile without network, installers or AI processes.
/// </summary>
public partial class MaintenanceServices(UserFolders folders)
{
    public const string EngineName = "NexusMaintenance.exe";

    /// <summary>NexusKeypad's installer (1.12.2): its files are in place, Logi Options+ awaits the user's approval.</summary>
    public const int KeypadAwaitsApproval = 3;
    public const string KeypadApprovalSteps = "In Logi Options+: MX Keypad > Customize keys > All actions > NexusKeypad > the button that approves and loads it " +
        "(in French: Personnaliser les touches > Toutes les actions > NexusKeypad > Approuver et charger).";
    const string Owner = "pironjulien";

    public UserFolders Folders { get; } = folders;

    /// <summary>Tests only (--test-catalog, --test-engines): the release being checked before it is published.</summary>
    public TestRelease? TestRelease { get; init; }

    /// <summary>
    /// The tag of the test release: its catalogue's version, which must be this engine's own, and this engine must be
    /// the one its SHA256SUMS.txt lists (by SHA-256). Nothing is downloaded or replaced.
    /// </summary>
    public string TestReleaseTag(TestRelease test)
    {
        var version = JsonFiles.Read(Path.Combine(test.Catalog, ".claude-plugin", "marketplace.json"))?.Item("metadata")?.Text("version");
        if (version != ManagerVersion)
            throw new InvalidDataException($"The test catalogue {test.Catalog} is version {version ?? "unknown"}, not this engine's {ManagerVersion}.");
        var manifest = Path.Combine(test.Engines, "SHA256SUMS.txt");
        var expected = ReleaseRules.ExpectedSha256(File.ReadAllText(manifest), PublishedEngineName);
        if (!expected.Equals(ManagerSha256(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"This engine is not the {PublishedEngineName} that {manifest} lists (SHA-256 mismatch).");
        return "v" + version;
    }

    static readonly Lazy<HttpClient> Http = new(() =>
    {
        var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true }) { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NexusSystem-maintenance");
        return http;
    });

    /// <summary>This engine's version: the NexusSystem catalog release it was published with.</summary>
    public virtual string ManagerVersion => Assembly.GetEntryAssembly()?.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "0.0.0";

    /// <summary>The SHA-256 of the running engine's own file.</summary>
    public virtual string ManagerSha256() => Sha256(Environment.ProcessPath ?? throw new InvalidOperationException("The engine's own file is unknown."));

    public static string Sha256(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    /// <summary>The published engine of this PC's architecture: arm64 on an ARM64 Windows (even from an emulated process).</summary>
    public static string PublishedEngineName => RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "NexusMaintenance-arm64.exe" : "NexusMaintenance-x64.exe";

    public virtual void WriteStatus(MaintenanceReceipt state)
    {
        var path = MaintenanceUpdates.StatusPath(Folders);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = $"{path}.{Environment.ProcessId}.tmp";
        File.WriteAllText(temporary, state.ToJson(), new UTF8Encoding(false));
        Replace(temporary, path);
    }

    /// <summary>History files are bounded: past this size the file becomes history.1.jsonl (one generation).</summary>
    public const long HistoryMaxBytes = 1_000_000;

    /// <summary>
    /// Appends a finished run's line to maintenance\history.jsonl, so the runs before the last receipt stay readable.
    /// Never throws: the history never changes a run's outcome (a write it cannot make goes to errors.log).
    /// </summary>
    public virtual void AppendHistory(string line)
    {
        var path = MaintenanceUpdates.HistoryPath(Folders);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var info = new FileInfo(path);
            if (info.Exists && info.Length > HistoryMaxBytes) File.Move(path, Path.ChangeExtension(path, ".1.jsonl"), overwrite: true);
            File.AppendAllText(path, line + "\n", new UTF8Encoding(false));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Errors.Error($"Cannot append to {path}", error);
        }
    }

    /// <summary>maintenance\errors.log: what a run could not record in its receipt or history.</summary>
    public ErrorLog Errors => new(MaintenanceUpdates.ErrorLogPath(Folders));

    /// <summary>A secret's value masked in a text written to a file (installer output): never the value itself.</summary>
    public static string Redact(string text, string? secret) =>
        secret is { Length: >= 8 } && text.Contains(secret, StringComparison.Ordinal) ? text.Replace(secret, "[NEXUS_MCP_TOKEN]", StringComparison.Ordinal) : text;

    /// <summary>
    /// A finished temporary file takes its destination's place. Windows refuses while another process reads the
    /// destination (the app, an AI, an antivirus) and .NET then names no file ("Access to the path is denied"): a
    /// short wait first, then the refusal names the file it could not replace.
    /// </summary>
    public static void Replace(string temporary, string destination)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(temporary, destination, overwrite: true);
                return;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                if (attempt < 5)
                {
                    Thread.Sleep(200);
                    continue;
                }
                throw new IOException($"Cannot replace {destination} ({error.GetType().Name}: {error.Message}); another program holds it or Windows denies the write.", error);
            }
        }
    }

    /// <summary>A failure as the status file says it: the engine's own refusals as written, anything else with its kind
    /// (the native engine carries the framework's messages as short keys).</summary>
    public static string Describe(Exception error) =>
        error is InvalidOperationException or InvalidDataException or TimeoutException ? error.Message : $"{error.GetType().Name}: {error.Message}";

    /// <summary>The product state the app shows (~\.nexus\status\&lt;key&gt;.json): its other fields are kept.</summary>
    public virtual void WriteProductStatus(string key, string installed, string? published)
    {
        var path = Path.Combine(Folders.Nexus, "status", key + ".json");
        JsonObject? kept = null;
        try { if (File.Exists(path)) kept = JsonNode.Parse(File.ReadAllText(path)) as JsonObject; }
        catch (JsonException) { /* cut short or zeroed by a power cut: written anew, it would fail this product at every run */ }
        var record = kept ?? [];
        record["product"] = key;
        record["version"] = installed;
        record["latest"] = published;
        record["state"] = "idle";
        record["checked_at"] = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        record["message"] = "up to date";
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = $"{path}.{Environment.ProcessId}.tmp";
        File.WriteAllText(temporary, Serialize(record) + "\n", new UTF8Encoding(false));
        Replace(temporary, path);
    }

    static string Serialize(JsonNode node)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })) node.WriteTo(writer);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    public virtual IReadOnlyList<string> FindAiApps() => AiApps.FindKeys(Folders);

    /// <summary>The user's daemon credential, from the user environment (an AI started before installation lacks it).</summary>
    public virtual string? Token() => Environment.GetEnvironmentVariable("NEXUS_MCP_TOKEN", EnvironmentVariableTarget.User) is { Length: > 0 } token ? token : null;

    [GeneratedRegex(@"/releases/tag/(v[0-9][^/?#]*)$")]
    private static partial Regex TagLocation();

    /// <summary>
    /// The latest release's tag from the redirect of github.com/&lt;repo&gt;/releases/latest: no GitHub API (60 anonymous
    /// requests an hour per IP); the API stays as a fallback.
    /// </summary>
    public virtual async Task<string> LatestTagAsync(string repository, CancellationToken cancel)
    {
        try
        {
            using var handler = new HttpClientHandler { AllowAutoRedirect = false };
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("NexusSystem-maintenance");
            using var response = await http.GetAsync(new Uri($"https://github.com/{Owner}/{repository}/releases/latest"), cancel).ConfigureAwait(false);
            if (TagLocation().Match(response.Headers.Location?.ToString() ?? "") is { Success: true } tag) return tag.Groups[1].Value;
        }
        catch (HttpRequestException) { /* the API below */ }
        catch (TaskCanceledException) when (!cancel.IsCancellationRequested) { /* the API below */ }
        var body = await HttpRetry.GetAsync(new Uri($"https://api.github.com/repos/{Owner}/{repository}/releases/latest"), async (url, token) =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var answer = await Http.Value.SendAsync(request, token).ConfigureAwait(false);
            answer.EnsureSuccessStatusCode();
            return await answer.Content.ReadAsStringAsync(token).ConfigureAwait(false);
        }, cancel).ConfigureAwait(false);
        return PublishedTag(repository, body);
    }

    /// <summary>The tag in the API's answer; one cut short is refused as any other invalid data, not as a JSON fault.</summary>
    internal static string PublishedTag(string repository, string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.Text("tag_name") ?? throw new InvalidDataException($"{repository} has no published release.");
        }
        catch (JsonException error) { throw new InvalidDataException($"GitHub's answer about {repository}'s latest release could not be read.", error); }
    }

    protected virtual async Task<string> ManifestAsync(string repository, string tag, CancellationToken cancel) =>
        await HttpRetry.GetAsync(new Uri($"https://github.com/{Owner}/{repository}/releases/download/{tag}/SHA256SUMS.txt"), Http.Value.GetStringAsync, cancel).ConfigureAwait(false);

    /// <summary>A product's installer (get.ps1) of its latest release, checked against that release's checksums and
    /// its build provenance.</summary>
    public virtual async Task<PublishedFile> PublishedInstallerAsync(string repository, string work, CancellationToken cancel)
    {
        var folder = Path.Combine(work, repository);
        Directory.CreateDirectory(folder);
        return await PublishedAssetAsync(repository, "get.ps1", Path.Combine(folder, "get.ps1"), cancel).ConfigureAwait(false);
    }

    /// <summary>A file of a product's latest release, written to <paramref name="file"/> only once checked against that
    /// release's checksums and its build provenance.</summary>
    public virtual async Task<PublishedFile> PublishedAssetAsync(string repository, string name, string file, CancellationToken cancel)
    {
        var tag = await LatestTagAsync(repository, cancel).ConfigureAwait(false);
        if (!ReleaseRules.InstallableTag().IsMatch(tag)) throw new InvalidDataException($"Unsupported release tag for {repository}.");
        var expected = ReleaseRules.ExpectedSha256(await ManifestAsync(repository, tag, cancel).ConfigureAwait(false), name);
        await DownloadVerifiedAsync(repository, tag, name, file, expected, cancel).ConfigureAwait(false);
        return new PublishedFile(tag, tag[1..].Split('-')[0], file, expected);
    }

    /// <summary>The published maintenance engine's release and checksum, without downloading it.</summary>
    public virtual async Task<PublishedFile> PublishedEngineAsync(CancellationToken cancel)
    {
        var tag = await LatestTagAsync("NexusSystem", cancel).ConfigureAwait(false);
        var version = ReleaseRules.TagVersion(tag);
        var expected = ReleaseRules.ExpectedSha256(await ManifestAsync("NexusSystem", tag, cancel).ConfigureAwait(false), PublishedEngineName);
        return new PublishedFile(tag, version, PublishedEngineName, expected);
    }

    /// <summary>Downloads and checks the published engine, then makes it the durable one; returns its path.</summary>
    public virtual async Task<string> InstallPublishedEngineAsync(PublishedFile published, string work, CancellationToken cancel)
    {
        Directory.CreateDirectory(work);
        var download = Path.Combine(work, published.Path);
        await DownloadVerifiedAsync("NexusSystem", published.Tag, published.Path, download, published.Sha256, cancel).ConfigureAwait(false);
        // The same replacement as an installation: this engine, running, steps aside, and comes back if the published
        // one cannot take its place (until 1.12.19 this path had its own copy, which left no engine at all then).
        var durable = MaintenanceUpdates.ExecutablePath(Folders);
        new MaintenanceSetup(Folders).InstallEngineFile(new EngineFile(download, published.Sha256), durable);
        return durable;
    }

    /// <summary>Puts this engine back at the durable path after the one that replaced it did not run.</summary>
    public virtual bool RestoreEngine(string sha256, string failedSha256) =>
        new MaintenanceSetup(Folders).RestoreEngine(MaintenanceUpdates.ExecutablePath(Folders), sha256, failedSha256);

    /// <summary>Between two attempts to put this engine back: an antivirus holds the file it is scanning for a while.</summary>
    public virtual TimeSpan RestorePause => TimeSpan.FromSeconds(5);

    /// <summary>The published engine's whole first cycle, installers included: with its download before it
    /// (<see cref="HttpRetry.DownloadLimit"/>), within the task's 30 minutes.</summary>
    public static readonly TimeSpan HandOverTimeout = TimeSpan.FromMinutes(25);

    /// <summary>A download that receives nothing for this long is given up (HttpRetry then tries it again).</summary>
    public static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(60);

    static async Task DownloadVerifiedAsync(string repository, string tag, string name, string file, string expected, CancellationToken cancel)
    {
        var bytes = await HttpRetry.DownloadAsync(Http.Value, new Uri($"https://github.com/{Owner}/{repository}/releases/download/{tag}/{name}"), StallTimeout, HttpRetry.DownloadLimit, cancel).ConfigureAwait(false);
        if (!Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"SHA-256 mismatch for {name} of {repository} {tag}: the download is not the published file.");
        // The build provenance too, always and before the file exists on disk (Provenance: the release's own Sigstore
        // bundle, verified here). A refused or uncheckable provenance never degrades to checksums.
        await Provenance.VerifyAsync(Http.Value, repository, tag, expected, Provenance.ProductSigners(repository, tag), cancel).ConfigureAwait(false);
        await File.WriteAllBytesAsync(file, bytes, cancel).ConfigureAwait(false);
    }

    /// <summary>Starts the durable engine for this cycle once the lock is released, and waits for its verdict.</summary>
    public virtual Task<int> RunEngineAsync(string engine, IReadOnlyList<string> arguments, CancellationToken cancel) =>
        Task.Run(() => Run(engine, arguments, timeout: HandOverTimeout).Code, cancel);

    /// <summary>Exactly the parameters an update needs, read from the downloaded installer itself, never from its version.</summary>
    public virtual void CheckInstallerContract(string file, IReadOnlyList<string> parameters)
    {
        var declared = ReleaseRules.ScriptParameters(File.ReadAllText(file));
        if (parameters.Any(p => !declared.Contains(p, StringComparer.OrdinalIgnoreCase)))
            throw new InvalidOperationException("The verified installer does not declare the required update-only contract; it was not executed.");
    }

    /// <summary>
    /// One file per installer run under maintenance\logs, indexed in the history; only 20 are kept, the outputs of
    /// failed (or interrupted) runs before those of successful ones (renamed *.ok.log), the newest first.
    /// </summary>
    public virtual string InstallerLogPath(string key)
    {
        var folder = MaintenanceUpdates.InstallerLogFolder(Folders);
        Directory.CreateDirectory(folder);
        foreach (var old in new DirectoryInfo(folder).EnumerateFiles("*.log")
            .OrderBy(f => f.Name.EndsWith(".ok.log", StringComparison.OrdinalIgnoreCase)).ThenByDescending(f => f.LastWriteTimeUtc).Skip(19))
        {
            try { old.Delete(); }
            catch (IOException) { /* in use: next time */ }
        }
        return Path.Combine(folder, $"{key}-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Environment.ProcessId}.log");
    }

    [LibraryImport("kernel32.dll")]
    private static partial uint GetOEMCP();

    /// <summary>
    /// How long one product's installer may take, its download included: a stuck one fails alone and the next products
    /// are still maintained, instead of holding the run until the task's 30 minutes end it without a receipt.
    /// </summary>
    public virtual TimeSpan InstallerTimeout => TimeSpan.FromMinutes(10);

    /// <summary>
    /// A product's published installer in a hidden Windows PowerShell, its output and errors written to the log
    /// (UTF-8), so a failed installer stays readable. NEXUS_PACK marks an unattended run. One still running after
    /// <see cref="InstallerTimeout"/> is stopped with its child processes and reported.
    /// </summary>
    public virtual async Task<int> RunInstallerAsync(string what, string file, IReadOnlyList<string> arguments, string log, string? targets, CancellationToken cancel)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        // The hidden child writes in its console's OEM code page.
        var encoding = CodePagesEncodingProvider.Instance.GetEncoding((int)GetOEMCP()) ?? Encoding.UTF8;
        (start.StandardOutputEncoding, start.StandardErrorEncoding) = (encoding, encoding);
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "RemoteSigned", "-File", file }.Concat(arguments))
            start.ArgumentList.Add(argument);
        start.Environment["NEXUS_PACK"] = "1";
        // A PowerShell 7 parent's module path must not make Windows PowerShell load incompatible modules
        // (Get-FileHash then disappears and the installer fails its integrity check).
        start.Environment.Remove("PSModulePath");
        if (targets is null) start.Environment.Remove("NEXUS_PACK_TARGETS"); else start.Environment["NEXUS_PACK_TARGETS"] = targets;
        var secret = Token();
        if (secret is not null) start.Environment["NEXUS_MCP_TOKEN"] = secret;
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        using var writer = new StreamWriter(log, false, new UTF8Encoding(false)) { AutoFlush = true };
        await writer.WriteLineAsync($"{what}, {DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture)}").ConfigureAwait(false);
        await writer.WriteLineAsync($"{file} {string.Join(' ', arguments)}").ConfigureAwait(false);
        await writer.WriteLineAsync().ConfigureAwait(false);
        var gate = new object();
        var closed = false;
        // The installer receives the daemon credential: whatever it prints, the log never carries its value.
        void Write(string? line)
        {
            if (line is null) return;
            lock (gate)
            {
                if (!closed) writer.WriteLine(Redact(line, secret));
            }
        }
        int code;
        using (var process = Process.Start(start) ?? throw new InvalidOperationException("powershell.exe did not start."))
        {
            // Read here rather than by BeginOutputReadLine: WaitForExitAsync would then also wait for the end of the output,
            // which never comes when the installer leaves a process running with it (10 minutes, then a false failure).
            Task[] written = [LinesAsync(process.StandardOutput, Write), LinesAsync(process.StandardError, Write)];
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
            limit.CancelAfter(InstallerTimeout);
            try { await process.WaitForExitAsync(limit.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
            {
                try { process.Kill(entireProcessTree: true); }
                catch (Exception stop) when (stop is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException) { /* already gone, or not all of it could be stopped */ }
                var stopped = $"did not finish within {InstallerTimeout.TotalSeconds:0} s and was stopped.";
                lock (gate)
                {
                    writer.WriteLine();
                    writer.WriteLine($"The installer {stopped}");
                    closed = true;  // a process that escaped the stop may still write
                }
                throw new TimeoutException($"The product installer {stopped} Installer output: {log}");
            }
            code = process.ExitCode;
            await Task.WhenAny(Task.WhenAll(written), Task.Delay(OutputGrace, cancel)).ConfigureAwait(false);
            lock (gate)
            {
                writer.WriteLine();
                writer.WriteLine($"Exit code: {code}");
                closed = true;  // a process it left running may still write
            }
        }
        return code;
    }

    static Task LinesAsync(StreamReader reader, Action<string?> write) => Task.Run(async () =>
    {
        try { while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line) write(line); }
        catch (Exception error) when (error is IOException or ObjectDisposedException or OperationCanceledException) { /* closed with the process, its output already read */ }
    });

    /// <summary>The installed version as the product's installer recorded it, checked against its files.</summary>
    public virtual string? InstalledVersion(MaintenanceProduct product)
    {
        switch (product.Key)
        {
            case "windows":
                return WindowsRuntime.ReadInstallation(Folders)?.Version;
            case "browser":
            {
                var record = JsonFiles.Read(Path.Combine(Folders.LocalAppData, "NexusBrowser", "current.json"));
                var fingerprint = record?.Text("fingerprint");
                var executable = record?.Text("exe");
                if (fingerprint is null || !Hex64().IsMatch(fingerprint) || string.IsNullOrEmpty(executable)) return null;
                var expected = Path.Combine(Folders.LocalAppData, "NexusBrowser", "versions", fingerprint[..16], "NexusBrowser.exe");
                if (!executable.Equals(expected, StringComparison.OrdinalIgnoreCase) || !File.Exists(expected)) return null;
                var assembly = Path.Combine(Path.GetDirectoryName(expected)!, "NexusBrowser.dll");
                if (!File.Exists(assembly)) assembly = expected;
                return Sha256(assembly).Equals(fingerprint, StringComparison.OrdinalIgnoreCase) ? record!.Value.Text("version") : null;
            }
            case "keypad":
            {
                // The complete edition its installer copied into the Logitech plugin service's folder.
                var package = Path.Combine(Folders.LocalAppData, "Logi", "LogiPluginService", "Plugins", "NexusKeypad", "metadata", "LoupedeckPackage.yaml");
                if (!File.Exists(package)) return null;
                return File.ReadLines(package).Select(line => KeypadVersion().Match(line)).FirstOrDefault(m => m.Success)?.Groups[1].Value;
            }
        }
        // NexusRelay and NexusAndroid record the engine their installation ended on (engine.txt): that one alone is
        // installed. A newer folder left by a failed installation is not, and an engine that is gone is no version.
        if (EnginePointer(product) is { } pointed) return EngineFileVersion(pointed);
        // Without that record (NexusFree, older engines): the highest version among the engines the installer unpacked.
        var (folder, pattern, name) = product.Key switch
        {
            "android" => (Path.Combine(Folders.Nexus, "nexus-android", "releases"), "*", "NexusAndroid.exe"),
            "relay" => (Path.Combine(Folders.LocalAppData, "NexusRelay", "versions"), "*", "NexusRelay.exe"),
            "free" => (Path.Combine(Folders.Nexus, "nexus-free"), null, "NexusFree.exe"),
            _ => (null, null, null),
        };
        if (folder is null || !Directory.Exists(folder)) return null;
        var files = pattern is null ? [Path.Combine(folder, name!)] : Directory.EnumerateDirectories(folder, pattern).Select(d => Path.Combine(d, name!));
        return files.Select(EngineFileVersion).OfType<string>().Select(Version.Parse).Order().LastOrDefault()?.ToString();
    }

    /// <summary>The x.y.z an engine file carries, or null when it is absent, unreadable (an antivirus blocks it) or unversioned.</summary>
    static string? EngineFileVersion(string file)
    {
        try
        {
            if (!File.Exists(file)) return null;
            using (File.OpenRead(file)) { }
            return EngineVersion().Match(FileVersionInfo.GetVersionInfo(file).ProductVersion ?? "") is { Success: true } match ? match.Groups[1].Value : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// The engine a product's own record names as installed, or null when the product keeps none:
    /// ~\.nexus\nexus-relay\engine.txt ("version|path", the path relative to the user profile) and
    /// ~\.nexus\nexus-android\engine.txt (the path, relative to that folder), each written at the end of a successful
    /// installation.
    /// </summary>
    public string? EnginePointer(MaintenanceProduct product)
    {
        var (state, root) = product.Key switch
        {
            "relay" => (Path.Combine(Folders.Nexus, "nexus-relay"), Folders.Home),
            "android" => (Path.Combine(Folders.Nexus, "nexus-android"), Path.Combine(Folders.Nexus, "nexus-android")),
            _ => (null, null),
        };
        if (state is null) return null;
        try
        {
            var line = File.ReadLines(Path.Combine(state, "engine.txt")).FirstOrDefault()?.Trim() ?? "";
            var path = line[(line.LastIndexOf('|') + 1)..];
            if (path.Length == 0 || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return null;
            return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(root!, path));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
    }

    /// <summary>
    /// The engine a product's record names as installed when that file is gone or cannot be read (removed, or
    /// quarantined by an antivirus after its installation); null when the engine is there or the product keeps no record.
    /// </summary>
    public virtual string? MissingEngine(MaintenanceProduct product) =>
        EnginePointer(product) is { } pointed && EngineFileVersion(pointed) is null ? pointed : null;

    /// <summary>Whether an installation of NexusWindows or NexusBrowser left its record, verified or not.</summary>
    public bool HasInstallationRecord(MaintenanceProduct product) => product.Key switch
    {
        "windows" => File.Exists(Path.Combine(Folders.Nexus, "nexus-windows", "installation.json")),
        "browser" => File.Exists(Path.Combine(Folders.LocalAppData, "NexusBrowser", "current.json")),
        _ => false,
    };

    /// <summary>
    /// Whether Logi Options+ really loaded this NexusKeypad version. Its files in place prove nothing: Logi Options+ 3.10
    /// loads a plugin from outside its Marketplace only once the user approved it (2026-12-21: 1.12.1 and 1.12.2 both
    /// "installed", the keypad showing only yellow triangles). The plugin service's own logs tell, the newest line wins:
    /// NexusKeypad.log names a version it loaded, Disabled.log one it kept off. Without the loading line, the plugin's
    /// record of its last load (~\.nexus\status\keypad.json) stands, only when this edition wrote it: the Marketplace
    /// editions write the same file, with the same version numbers.
    /// </summary>
    public PluginLoad KeypadLoad(string version)
    {
        var (installed, running) = LogiPluginService();
        if (!installed) return PluginLoad.NotRunning;  // what an uninstalled Logi Options+ left in the profile says nothing
        var loaded = KeypadLogged("NexusKeypad.log", "True", version);
        var refused = KeypadLogged("Disabled.log", "False", version);
        if (loaded is { } on && (refused is not { } off || on.Line >= off.Line)) return PluginLoad.Loaded;
        if (KeypadRecordedLoad(version) is { } recorded && (refused is not { } kept || recorded >= kept.At)) return PluginLoad.Loaded;
        if (refused is not null) return PluginLoad.Refused;
        return running ? PluginLoad.Unconfirmed : PluginLoad.NotRunning;
    }

    /// <summary>
    /// What Logi Options+ did with the NexusKeypad installed here, read now (the app shows it as it changes, without
    /// waiting for the next maintenance run); null when the complete edition is not installed or is being replaced.
    /// </summary>
    public PluginLoad? InstalledKeypadLoad()
    {
        try { return InstalledVersion(MaintenanceProduct.All.Single(p => p.Key == "keypad")) is { } version ? KeypadLoad(version) : null; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>When NexusKeypad itself recorded a load of this version, or null.</summary>
    DateTimeOffset? KeypadRecordedLoad(string version)
    {
        try
        {
            return JsonFiles.Read(Path.Combine(Folders.Nexus, "status", "keypad.json")) is { } record && record.Text("version") == version &&
                record.Text("message") == "installed by get.ps1" &&
                DateTimeOffset.TryParse(record.Text("checked_at"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at) ? at : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) { return null; }  // unreadable: no proof
    }

    /// <summary>Whether the Logitech plugin service (Logi Options+) is installed on this PC, and running.</summary>
    public virtual (bool Installed, bool Running) LogiPluginService()
    {
        var processes = Process.GetProcessesByName("LogiPluginService");
        foreach (var process in processes) process.Dispose();
        var program = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Logi", "LogiPluginService", "LogiPluginService.exe");
        return (processes.Length > 0 || File.Exists(program), processes.Length > 0);
    }

    /// <summary>
    /// The last line of a plugin service log that says NexusKeypad was loaded ("True") or kept off ("False") in this
    /// version, or null. Line: the service's local time, to compare its lines with each other. At: that moment, never
    /// later than the log's last write (a time zone changed since would read a local time hours too late).
    /// </summary>
    (DateTime Line, DateTimeOffset At)? KeypadLogged(string log, string enabled, string version)
    {
        var path = Path.Combine(Folders.LocalAppData, "Logi", "LogiPluginService", "Logs", "plugin_logs", log);
        try
        {
            // The service may still hold its log open.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            DateTime? last = null;
            while (reader.ReadLine() is { } line)
            {
                if (KeypadLogLine().Match(line) is { Success: true } match && match.Groups[2].Value == enabled && match.Groups[3].Value == version &&
                    DateTime.TryParseExact(match.Groups[1].Value, "yyyy-MM-dd'T'HH-mm-ss-fff", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
                    last = at;
            }
            if (last is not { } found) return null;
            var (moment, written) = (new DateTimeOffset(found), new DateTimeOffset(File.GetLastWriteTimeUtc(path)));
            return (found, moment < written ? moment : written);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    [GeneratedRegex(@"^(\S+) .*Plugin 'NexusKeypad' enabled '(True|False)' version '([^']+)'")]
    private static partial Regex KeypadLogLine();

    [GeneratedRegex("^[a-f0-9]{64}$")]
    private static partial Regex Hex64();

    [GeneratedRegex(@"^version:\s*(\d+\.\d+\.\d+)\s*$")]
    private static partial Regex KeypadVersion();

    [GeneratedRegex(@"^(\d+\.\d+\.\d+)")]
    private static partial Regex EngineVersion();

    [GeneratedRegex(@"^release v\d+\.\d+\.\d+(-dev\.\d+)?$")]
    private static partial Regex ReleaseSource();

    /// <summary>
    /// How the installed bytes arrived: release, repository or unknown. A checkout need not still exist: moving its
    /// source is not permission to replace the installed development engine with a public release.
    /// </summary>
    public virtual string InstallationSource(MaintenanceProduct product)
    {
        if (product.Key == "windows")
        {
            var source = JsonFiles.Read(Path.Combine(Folders.Nexus, "nexus-windows", "installation.json"))?.Item("SourceRoot")?.ToString() ?? "";
            // A stable release carries its build's files unchanged, so its installer may name the build tag (-dev.N).
            if (ReleaseSource().IsMatch(source)) return "release";
            if (Path.IsPathRooted(source)) return "repository";
        }
        else if (product.Key == "browser" &&
            JsonFiles.Read(Path.Combine(Folders.LocalAppData, "NexusBrowser", "current.json"))?.Text("exe") is { Length: > 0 } executable &&
            Path.GetDirectoryName(executable) is { } folder)
        {
            var source = JsonFiles.Read(Path.Combine(folder, "installation.json"))?.Item("repository_root")?.ToString() ?? "";
            if (Path.IsPathRooted(source))
            {
                var published = Path.Combine(Folders.LocalAppData, "NexusBrowser", "app");
                return Path.GetFullPath(source).TrimEnd('\\', '/').Equals(Path.GetFullPath(published).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase) &&
                    !Path.Exists(Path.Combine(source, ".git")) ? "release" : "repository";
            }
        }
        return "unknown";
    }

    /// <summary>The running engines of a product and the AI hosts that own them (live processes and endpoints only).</summary>
    public virtual LoadedEngines LoadedVersions(MaintenanceProduct product) => RuntimeObservation.Observe(product, Folders, NativeProcesses.Read());

    /// <summary>What each step of the current run took.</summary>
    public StepClock Clock { get; } = new();

    readonly CatalogueRefresh catalogues = new();

    /// <summary>
    /// A stamp of the public catalogues on NexusSystem's main branch (Claude Code's and Codex's), or null when GitHub
    /// does not answer. Unchanged, the AI apps' command lines have nothing new to fetch from them.
    /// </summary>
    public virtual async Task<string?> CatalogueStampAsync(CancellationToken cancel)
    {
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            foreach (var file in new[] { ".claude-plugin/marketplace.json", ".agents/plugins/marketplace.json" })
                hash.AppendData(await Http.Value.GetByteArrayAsync(new Uri($"https://raw.githubusercontent.com/{Owner}/NexusSystem/main/{file}"), cancel).ConfigureAwait(false));
            return Convert.ToHexStringLower(hash.GetHashAndReset());
        }
        catch (Exception error) when (error is HttpRequestException or IOException) { return null; }
        catch (TaskCanceledException) when (!cancel.IsCancellationRequested) { return null; }
    }

    /// <summary>Whether every catalogue route's plugin files are already the published version, read from disk only.</summary>
    public virtual bool PluginsCurrent(MaintenanceProduct product, IReadOnlyList<MaintenanceRoute> routes, string published) =>
        PluginMaintenance.Current(product, routes, published, Folders);

    /// <summary>Refreshes the public catalogue plugins of the routes that use them (Codex and Claude Code). A Codex plugin whole
    /// at the published version is left in place; null (a forced run): added again all the same.</summary>
    public virtual Task MaintainPluginsAsync(MaintenanceProduct product, IReadOnlyList<MaintenanceRoute> routes, string? published, CancellationToken cancel) =>
        Task.Run(() => PluginMaintenance.Refresh(product, routes, published, Folders, TestRelease?.Catalog, catalogues, Clock), cancel);

    /// <summary>
    /// How long one AI app command line may take. The task stops the whole run after 30 minutes
    /// (ExecutionTimeLimit): one stuck command must fail alone, early enough for the receipt to be written.
    /// </summary>
    public static readonly TimeSpan CommandTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// A program run hidden to its end, its output captured (UTF-8). Its standard input is always closed after the
    /// optional input (never inherited: a command line that waits on it would never end), and a command still
    /// running after the timeout is stopped with its child processes and reported.
    /// </summary>
    public static (int Code, string Output, string Error) Run(string file, IEnumerable<string> arguments, string? input = null, TimeSpan? timeout = null)
    {
        var start = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{Path.GetFileName(file)} did not start.");
        var error = new ProcessText(process.StandardError);
        var output = new ProcessText(process.StandardOutput);
        try
        {
            if (input is not null) process.StandardInput.Write(input);
            process.StandardInput.Close();
        }
        catch (IOException) { /* the program has already exited: its exit code tells */ }
        var limit = timeout ?? CommandTimeout;
        if (!process.WaitForExit(limit))
        {
            try { process.Kill(entireProcessTree: true); }
            catch (Exception stop) when (stop is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException) { /* already gone, or not all of it could be stopped */ }
            process.WaitForExit();
            Task.WaitAll([output.Ended, error.Ended], OutputGrace);
            var command = string.Join(' ', start.ArgumentList.Take(3));
            // What it said before it was stopped tells where it waited.
            var said = Cause(output.Read(), error.Read());
            var last = said is null ? " It wrote nothing." : $" Its last output: {said}";
            throw new TimeoutException($"{Path.GetFileName(file)} {command} did not finish within {limit.TotalSeconds:0} s and was stopped.{last}");
        }
        process.WaitForExit();
        Task.WaitAll([output.Ended, error.Ended], OutputGrace);
        return (process.ExitCode, output.Read(), error.Read());
    }

    /// <summary>
    /// How long the output of a program that has ended is still read. It normally ends with the program; a process it
    /// left running shares it, and its end then never comes.
    /// </summary>
    static readonly TimeSpan OutputGrace = TimeSpan.FromSeconds(5);

    /// <summary>A program's output as it comes, readable even when a process it left running keeps it open.</summary>
    sealed class ProcessText
    {
        readonly StringBuilder text = new();

        public ProcessText(StreamReader reader) => Ended = Task.Run(async () =>
        {
            var buffer = new char[4096];
            try
            {
                while (await reader.ReadAsync(buffer).ConfigureAwait(false) is > 0 and var read)
                    lock (text) text.Append(buffer, 0, read);
            }
            catch (Exception error) when (error is IOException or ObjectDisposedException or OperationCanceledException) { /* closed after the grace */ }
        });

        public Task Ended { get; }

        public string Read()
        {
            lock (text) return text.ToString();
        }
    }

    /// <summary>The end of a failed command's own explanation (its last error line, else its last output line), bounded.</summary>
    public static string Explain((int Code, string Output, string Error) run) =>
        Cause(run.Output, run.Error) is { } cause ? $"exit code {run.Code}: {cause}" : $"exit code {run.Code}";

    static string? Cause(string output, string error)
    {
        static string? Last(string text) => text.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.Length > 0);
        var cause = Last(error) ?? Last(output);
        return cause is { Length: > 300 } ? cause[..300] + "…" : cause;
    }
}

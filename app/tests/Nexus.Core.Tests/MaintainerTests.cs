using System.Security.Cryptography;
using System.Text.Json;
using Nexus.Core;
using Xunit;

namespace Nexus.Core.Tests;

/// <summary>
/// The hourly maintenance engine's real decisions on a throwaway profile: releases, installers, plugins and running
/// processes are stand-ins, so no network request, installer, AI process or real configuration is ever touched.
/// </summary>
sealed class FakeServices(UserFolders folders) : MaintenanceServices(folders)
{
    public string Version = "1.6.36";
    public string OwnSha = new('a', 64);
    public string EngineTag = "v1.6.36";
    public string EngineSha = new('a', 64);
    public Dictionary<string, string> Tags = new() { ["NexusSystem"] = "v1.6.35", ["NexusWindows"] = "v3.9.5", ["NexusBrowser"] = "v2.33.5" };
    public Dictionary<string, string?> Installed = new() { ["windows"] = "3.9.4" };
    public Dictionary<string, string> Sources = new() { ["windows"] = "release", ["browser"] = "release" };
    public IReadOnlyList<string> Found = ["codex", "claude-code"];
    public string? PluginVersion = "3.9.5";
    public List<string?> PluginsAt = [];
    public string Loaded = "3.9.4";
    public bool NetworkFailure, InstallerFailure, InstallerThrows;
    public int Installs, PluginRefresh, EngineRuns;
    public List<string> Downloads = [];
    public List<string?> RunInstallerTargets = [];
    public string? InstalledEngine;
    public IReadOnlyList<string> EngineArguments = [];
    public Action<string>? OnHistory;
    public override void AppendHistory(string line)
    {
        base.AppendHistory(line);
        OnHistory?.Invoke(line);
    }
    public string? KeptCatalogue, PluginFailure;

    public bool StatusFailure;
    public override void WriteStatus(MaintenanceReceipt state)
    {
        if (StatusFailure) throw new IOException("fixture: the status file is held by another program");
        base.WriteStatus(state);
    }

    public override string ManagerVersion => Version;
    public override string ManagerSha256() => OwnSha;
    public override string? Token() => "fixture credential";
    public Action? DuringRun;
    public override IReadOnlyList<string> FindAiApps()
    {
        DuringRun?.Invoke();
        return Found;
    }
    /// <summary>The product whose version file is being replaced: it cannot be read.</summary>
    public string? Replacing;
    public override string? InstalledVersion(MaintenanceProduct product) =>
        product.Key == Replacing ? throw new IOException("fixture: the file is used by another process") : Installed.GetValueOrDefault(product.Key);
    public override string InstallationSource(MaintenanceProduct product) => Sources.GetValueOrDefault(product.Key, "unknown");
    public Dictionary<string, string> Missing = [];
    public override string? MissingEngine(MaintenanceProduct product) => Missing.GetValueOrDefault(product.Key);

    public override Task<string> LatestTagAsync(string repository, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        return NetworkFailure ? throw new HttpRequestException("network unavailable") : Task.FromResult(Tags[repository]);
    }

    public override Task<PublishedFile> PublishedInstallerAsync(string repository, string work, CancellationToken cancel)
    {
        Downloads.Add(repository);
        if (NetworkFailure) throw new HttpRequestException("network unavailable");
        var tag = Tags[repository];
        return Task.FromResult(new PublishedFile(tag, tag[1..], Path.Combine(work, repository, "get.ps1"), new string('b', 64)));
    }

    public override Task<PublishedFile> PublishedEngineAsync(CancellationToken cancel)
    {
        if (NetworkFailure) throw new HttpRequestException("network unavailable");
        Downloads.Add("NexusSystem");
        return Task.FromResult(new PublishedFile(EngineTag, EngineTag[1..], PublishedEngineName, EngineSha));
    }

    public override Task<string> InstallPublishedEngineAsync(PublishedFile published, string work, CancellationToken cancel)
    {
        if (PlacementFailure is not null) throw PlacementFailure;
        if (RealSuccessor is not null)
        {
            // The real replacement, start and return of the engine's file; only the download is a stand-in.
            var file = Path.Combine(work, "engine.exe");
            File.WriteAllBytes(file, RealSuccessor);
            InstalledEngine = MaintenanceUpdates.ExecutablePath(Folders);
            new MaintenanceSetup(Folders).InstallEngineFile(new EngineFile(file, Sha256(file)), InstalledEngine);
            AfterPlacement?.Invoke(InstalledEngine);
            return Task.FromResult(InstalledEngine);
        }
        InstalledEngine = MaintenanceUpdates.ExecutablePath(Folders);
        return Task.FromResult(InstalledEngine);
    }

    public override Task<int> RunEngineAsync(string engine, IReadOnlyList<string> arguments, CancellationToken cancel)
    {
        EngineRuns++;
        EngineArguments = arguments;
        OnEngineRun?.Invoke();
        if (RealSuccessor is not null) return base.RunEngineAsync(engine, arguments, cancel);
        return EngineFailure is null ? Task.FromResult(EngineCode) : throw EngineFailure;
    }

    public Exception? PlacementFailure;
    public int EngineCode = 2;
    public Exception? EngineFailure;
    public List<string> Restored = [];
    /// <summary>When set, the published engine is this real file: Windows itself starts it, or refuses to.</summary>
    public byte[]? RealSuccessor;
    public Action<string>? AfterPlacement;
    public int RestoreBusy;
    public Action? OnEngineRun, OnRestorePause;
    public override TimeSpan RestorePause
    {
        get
        {
            OnRestorePause?.Invoke();
            return RealSuccessor is null ? TimeSpan.Zero : base.RestorePause;
        }
    }
    public override bool RestoreEngine(string sha256, string failedSha256)
    {
        Assert.Equal(EngineSha, failedSha256);
        if (RealSuccessor is not null)
        {
            Restored.Add(sha256);
            return base.RestoreEngine(sha256, failedSha256);
        }
        if (RestoreBusy-- > 0) throw new IOException("fixture: an antivirus holds the file");
        Restored.Add(sha256);
        return true;
    }

    /// <summary>The public catalogue's stamp; null, as when GitHub does not answer, by default.</summary>
    public string? Stamp;
    public bool PluginsOnDisk = true;
    public override Task<string?> CatalogueStampAsync(CancellationToken cancel) => Task.FromResult(Stamp);
    public override bool PluginsCurrent(MaintenanceProduct product, IReadOnlyList<MaintenanceRoute> routes, string published)
    {
        if (!PluginsOnDisk) return false;
        foreach (var route in routes) route.PluginVersion = published;
        return true;
    }

    public override void CheckInstallerContract(string file, IReadOnlyList<string> parameters) =>
        Assert.Contains("UpdateOnly", parameters);

    public override Task<int> RunInstallerAsync(string what, string file, IReadOnlyList<string> arguments, string log, string? targets, CancellationToken cancel)
    {
        if (RealInstaller is not null) return base.RunInstallerAsync(what, RealInstaller, arguments, log, targets, cancel);
        if (KeypadExit is { } exit)
        {
            Assert.Empty(arguments);
            File.WriteAllText(log, "fixture keypad installer output\n");
            Installs++;
            Installed["keypad"] = Tags["NexusKeypad"][1..];
            AfterKeypadInstall?.Invoke();
            return Task.FromResult(exit);
        }
        var product = MaintenanceProduct.All.Single(p => what == $"{p.Name} maintenance");
        Assert.Equal(product.InstallerOnly ? "" : "-UpdateOnly", string.Join(',', arguments));
        File.WriteAllText(log, "fixture installer output\nError: fixture cause\n");
        RunInstallerTargets.Add(targets);  // null, which means every AI app, is never taken for none
        if (InstallerThrows) throw new InvalidOperationException("fixture installer exception");
        Installs++;
        if (InstallerFailure) return Task.FromResult(1);
        Installed[product.Key] = Tags[product.Repository][1..];
        return Task.FromResult(0);
    }

    /// <summary>When set, the installer is this real script, stopped at a short limit (30 s: a slow ARM64 runner takes over 8 s to start Windows PowerShell).</summary>
    public string? RealInstaller;
    public override TimeSpan InstallerTimeout => TimeSpan.FromSeconds(30);

    /// <summary>NexusKeypad's installer: its exit code, and what Logi Options+ did meanwhile.</summary>
    public int? KeypadExit;
    public Action? AfterKeypadInstall;
    public (bool Installed, bool Running) Logi = (true, true);
    public override (bool Installed, bool Running) LogiPluginService() => Logi;

    public override Task MaintainPluginsAsync(MaintenanceProduct product, IReadOnlyList<MaintenanceRoute> routes, string? published, CancellationToken cancel)
    {
        PluginRefresh++;
        if (PluginFailure is not null) throw new InvalidOperationException(PluginFailure);
        PluginsAt.Add(published);
        var route = Assert.Single(routes);
        Assert.Equal("codex", route.Key);
        route.PluginVersion = PluginVersion;
        if (KeptCatalogue is not null) (route.State, route.Reason) = ("kept", KeptCatalogue);
        return Task.CompletedTask;
    }

    /// <summary>No engine runs under any AI app (NexusWindows installed but unused).</summary>
    public bool NothingRuns;
    /// <summary>When set, exactly what runs (several connections, unattested ones).</summary>
    public LoadedEngines? Engines;
    public override LoadedEngines LoadedVersions(MaintenanceProduct product) => Engines ??
        (NothingRuns ? new([], false, []) : new([Loaded], false, [new LoadedConnection("codex", Loaded, null)]));
}

[Collection("bridge")]
public class MaintainerTests
{
    static MaintenanceProduct Windows => MaintenanceProduct.All.Single(p => p.Key == "windows");
    static MaintenanceProduct Browser => MaintenanceProduct.All.Single(p => p.Key == "browser");

    static JsonElement Status(FakeProfile profile)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(MaintenanceUpdates.StatusPath(profile.Folders)));
        return document.RootElement.Clone();
    }

    static JsonElement Row(FakeProfile profile, int index = 0) => Status(profile).GetProperty("products")[index];

    static FakeProfile CodexProfile(string config)
    {
        Environment.SetEnvironmentVariable("CODEX_HOME", null);
        var profile = new FakeProfile(".codex");
        profile.Write(@".codex\config.toml", config);
        return profile;
    }

    [Fact]
    public void RoutesPreserveDisabledCustomAndOtherCatalogues()
    {
        var maintainer = (FakeProfile p) => new Maintainer(new FakeServices(p.Folders));
        using (var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=false"))
        {
            var before = File.ReadAllText(profile.Folders.CodexConfig);
            Assert.Equal("disabled", maintainer(profile).Profile(Windows, "codex").State);
            Assert.Equal(before, File.ReadAllText(profile.Folders.CodexConfig));
        }
        using (var profile = CodexProfile("[mcp_servers.nexus-windows]\ncommand='powershell.exe'\nargs=['custom.ps1']"))
            Assert.Equal("custom", maintainer(profile).Profile(Windows, "codex").Route);
        using (var profile = CodexProfile("[plugins.\"nexus-windows@personal\"]\nenabled=true"))
            Assert.Equal("kept", maintainer(profile).Profile(Windows, "codex").State);
        using (var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true"))
            Assert.Equal("catalogue", maintainer(profile).Profile(Windows, "codex").Route);
        using var folders = new FakeProfile();
        static JsonElement Json(string text) => JsonElement.Parse(text);
        Assert.False(Maintainer.OwnedJsonRoute("browser", Json("""{"url":"http://127.0.0.1:16182/mcp?agent=codex&custom=1"}"""), "codex", folders.Folders, null));
        var stable = Path.Combine(folders.Root, ".nexus", "nexus-windows", "NexusWindows.exe").Replace(@"\", @"\\", StringComparison.Ordinal);
        Assert.False(Maintainer.OwnedJsonRoute("windows", Json($$$"""{"command":"{{{stable}}}","args":["--mcp","--agent","codex"],"env":{"CUSTOM":"yes"}}"""), "codex", folders.Folders, null));
        Assert.True(Maintainer.OwnedJsonRoute("windows", Json($$$"""{"command":"{{{stable}}}","args":["--mcp","--agent","codex"]}"""), "codex", folders.Folders, null));
        // `claude mcp add`, which NexusWindows' installer runs, writes an empty env.
        Assert.True(Maintainer.OwnedJsonRoute("windows", Json($$$"""{"type":"stdio","command":"{{{stable}}}","args":["--mcp","--agent","claude"],"env":{}}"""), "claude", folders.Folders, null));
        Assert.True(Maintainer.OwnedJsonRoute("browser", Json("""{"serverUrl":"http://127.0.0.1:16182/mcp?agent=antigravity","headers":{"Authorization":"Bearer fixture credential"}}"""),
            "antigravity", folders.Folders, "fixture credential"));
        Assert.True(Maintainer.OwnedJsonRoute("relay", Json("""{"type":"http","url":"http://127.0.0.1:16181/mcp?agent=codex"}"""), "codex", folders.Folders, null));
        Assert.False(Maintainer.OwnedJsonRoute("relay", Json("""{"type":"http","url":"http://127.0.0.1:16181/mcp?agent=codex","disabled":true}"""), "codex", folders.Folders, null));
    }

    [Fact]
    public void ReceiptRoundTripsThroughTheAppsReader()
    {
        using var profile = new FakeProfile();
        var services = new FakeServices(profile.Folders);
        var receipt = new MaintenanceReceipt { State = "pending", Latest = "1.6.36", Catalogue = "v1.6.36", ActivationPending = true };
        receipt.Products.Add(new MaintenanceRow
        {
            Key = "windows", PublishedVersion = "3.9.5", InstalledVersion = "3.9.5", LoadedVersions = ["3.9.4"], State = "pending",
            Profiles = [new MaintenanceRoute { Key = "codex", State = "pending", Route = "catalogue", PluginVersion = "3.9.5", Observed = true, ActivationPending = true }],
        });
        services.WriteStatus(receipt);
        var read = MaintenanceUpdates.Read(profile.Folders)!;
        Assert.Equal("pending", read.State);
        Assert.True(read.IsFresh(DateTimeOffset.UtcNow));
        var row = Assert.Single(read.Products);
        Assert.Equal(("3.9.5", "3.9.5", "3.9.4"), (row.PublishedVersion, row.InstalledVersion, Assert.Single(row.LoadedVersions)));
        Assert.True(Assert.Single(row.Profiles).ActivationPending);
        var json = Row(profile).GetProperty("profiles")[0];
        Assert.Equal(JsonValueKind.Null, json.GetProperty("guideLoaded").ValueKind);
    }

    [Fact]
    public void InstalledVersionsRequireTheInstallersBytes()
    {
        using var profile = new FakeProfile();
        var services = new MaintenanceServices(profile.Folders);
        var native = Path.Combine(profile.Root, ".nexus", "nexus-windows", "native", new string('a', 64));
        var artifacts = new Dictionary<string, string>();
        foreach (var name in new[] { "NexusWindows.exe", "NexusWindows.dll", "NexusWindows.deps.json", "NexusWindows.runtimeconfig.json" })
            artifacts[name] = MaintenanceServices.Sha256(profile.Write(Path.Combine(native, name), "fixture " + name));
        profile.Write(@".nexus\nexus-windows\installation.json", JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["Schema"] = 2, ["Version"] = "3.9.4", ["SourceRoot"] = "release v3.9.4", ["NativeHash"] = new string('a', 64),
            ["NativeExecutable"] = Path.Combine(native, "NexusWindows.exe"), ["NativeArtifacts"] = artifacts,
        }));
        Assert.Equal("3.9.4", services.InstalledVersion(Windows));
        Assert.Equal("release", services.InstallationSource(Windows));
        File.WriteAllText(Path.Combine(native, "NexusWindows.dll"), "modified");
        Assert.Null(services.InstalledVersion(Windows));

        var fingerprint = Convert.ToHexStringLower(SHA256.HashData("browser engine"u8));
        var version = Path.Combine(profile.Root, @"AppData\Local\NexusBrowser\versions", fingerprint[..16]);
        var engine = profile.Write(Path.Combine(version, "NexusBrowser.exe"), "browser engine");
        profile.Write(@"AppData\Local\NexusBrowser\current.json", JsonSerializer.Serialize(new { version = "2.33.4", exe = engine, fingerprint }));
        Assert.Equal("2.33.4", services.InstalledVersion(Browser));
        profile.Write(Path.Combine(version, "installation.json"), JsonSerializer.Serialize(new { repository_root = Path.Combine(profile.Root, "moved", "NexusBrowser") }));
        Assert.Equal("repository", services.InstallationSource(Browser));
        var published = Path.Combine(profile.Root, @"AppData\Local\NexusBrowser\app");
        profile.Write(Path.Combine(version, "installation.json"), JsonSerializer.Serialize(new { repository_root = published }));
        Assert.Equal("release", services.InstallationSource(Browser));
        profile.Write(Path.Combine(published, ".git"), "gitdir: a checkout marker");
        Assert.Equal("repository", services.InstallationSource(Browser));
        File.Delete(Path.Combine(version, "installation.json"));
        Assert.Equal("unknown", services.InstallationSource(Browser));

        var keypad = profile.Write(@"AppData\Local\Logi\LogiPluginService\Plugins\NexusKeypad\metadata\LoupedeckPackage.yaml", "name: NexusKeypad\nversion: 1.8.47\n");
        Assert.Equal("1.8.47", services.InstalledVersion(MaintenanceProduct.All.Single(p => p.Key == "keypad")));
        File.Delete(keypad);
        Assert.Null(services.InstalledVersion(MaintenanceProduct.All.Single(p => p.Key == "keypad")));
    }

    [Fact]
    public void LoadedRuntimeNeedsRealHostBirthAndAssemblyBytes()
    {
        using var profile = new FakeProfile();
        var native = Path.Combine(profile.Root, ".nexus", "nexus-windows", "native", new string('a', 64));
        var engine = profile.Write(Path.Combine(native, "NexusWindows.exe"), "engine");
        var assembly = profile.Write(Path.Combine(native, "NexusWindows.dll"), "assembly");
        var digest = MaintenanceServices.Sha256(assembly);
        profile.Write(@".nexus\nexus-windows\installation.json", JsonSerializer.Serialize(new
        {
            NativeExecutable = engine, NativeArtifacts = new Dictionary<string, string>
            {
                ["NexusWindows.exe"] = MaintenanceServices.Sha256(engine), ["NexusWindows.dll"] = digest,
                ["NexusWindows.deps.json"] = new string('d', 64), ["NexusWindows.runtimeconfig.json"] = new string('e', 64),
            },
        }));
        var birth = DateTime.UtcNow;
        profile.Write($@".nexus\status\runtime\windows-codex-800-{birth.Ticks}-session.json", JsonSerializer.Serialize(new
        {
            schema = 1, product = "windows", pid = 800, agent = "codex", state = "idle", processStartUtc = birth.ToString("O"),
            processStartTicks = birth.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture), executable = engine, assembly, assemblySha256 = digest, version = "3.9.5",
        }));
        var stable = Path.Combine(profile.Root, ".nexus", "nexus-windows", "NexusWindows.exe");
        List<ProcessInfo> Table(DateTime start, string launcher = "NexusWindows.exe") =>
        [
            new(800, 801, "NexusWindows.exe", $"\"{engine}\" --mcp --agent codex", engine, start),
            new(801, 802, launcher, "NexusWindows.exe --mcp --agent codex", launcher == "NexusWindows.exe" ? stable : @"C:\Windows\powershell.exe", start),
            new(802, 1, "codex.exe", "codex.exe app-server", @"C:\signed\codex.exe", start),
        ];
        var live = RuntimeObservation.Observe(Windows, profile.Folders, Table(birth));
        Assert.Equal(["3.9.5"], live.Versions);
        Assert.False(live.Unknown);
        Assert.Equal("codex", Assert.Single(live.Agents).Agent);
        live = RuntimeObservation.Observe(Windows, profile.Folders, Table(birth.AddSeconds(1)));
        Assert.Empty(live.Versions);
        Assert.True(live.Unknown);
        Assert.Null(Assert.Single(live.Agents).Version);  // an unattested connection stays in its AI's verdict
        Assert.Empty(RuntimeObservation.Observe(Windows, profile.Folders, Table(birth, "powershell.exe")).Versions);
        File.WriteAllText(assembly, "changed after receipt");
        live = RuntimeObservation.Observe(Windows, profile.Folders, Table(birth));
        Assert.Empty(live.Versions);
        Assert.True(live.Unknown);
    }

    // 2026-12-18: the installer sets the running stable launcher aside (NexusWindows.exe.old-<guid>); that launcher was
    // then taken for an unattested engine and hid the older engine below it, attested by its own receipt.
    [Fact]
    public void AnOlderEngineBelowASetAsideLauncherIsAttestedNotUnknown()
    {
        using var profile = new FakeProfile();
        var root = Path.Combine(profile.Root, ".nexus", "nexus-windows");
        string Engine(char folder, string bytes) => profile.Write(Path.Combine(root, "native", new string(folder, 64), "NexusWindows.exe"), bytes);
        var current = Engine('a', "engine 3.20.18");
        var old = Engine('b', "engine 3.20.13");
        profile.Write(@".nexus\nexus-windows\installation.json", JsonSerializer.Serialize(new
        {
            Version = "3.20.18", NativeExecutable = current,
            NativeArtifacts = new Dictionary<string, string> { ["NexusWindows.exe"] = MaintenanceServices.Sha256(current) },
        }));
        var birth = DateTime.UtcNow;
        void Receipt(int pid, string engine, string version) => profile.Write($@".nexus\status\runtime\windows-claude-{pid}-{birth.Ticks}-s.json", JsonSerializer.Serialize(new
        {
            schema = 1, product = "windows", pid, agent = "claude", state = "idle", processStartUtc = birth.ToString("O"),
            processStartTicks = birth.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture), executable = engine, assembly = engine,
            assemblySha256 = MaintenanceServices.Sha256(engine), version,
        }));
        Receipt(800, old, "3.20.13");
        Receipt(900, current, "3.20.18");
        var claude = Path.Combine(profile.Root, ".local", "bin", "claude.exe");
        var aside = Path.Combine(root, "NexusWindows.exe.old-033f177fe8444884bb3b651c153b5cd4");
        List<ProcessInfo> table =
        [
            new(800, 801, "NexusWindows.exe", $"\"{old}\" --mcp --agent claude", old, birth),
            new(801, 802, "NexusWindows.exe", $"{aside} --mcp --agent claude", aside, birth),
            new(802, 1, "claude.exe", "claude.exe --output-format stream-json", claude, birth),
            new(900, 901, "NexusWindows.exe", $"\"{current}\" --mcp --agent claude", current, birth),
            new(901, 902, "NexusWindows.exe", "NexusWindows.exe --mcp --agent claude", Path.Combine(root, "NexusWindows.exe"), birth),
            new(902, 1, "claude.exe", "claude.exe --output-format stream-json", claude, birth),
        ];
        Assert.True(RuntimeObservation.IsStableLauncher(aside, profile.Folders));
        Assert.False(RuntimeObservation.IsStableLauncher(Path.Combine(profile.Root, "NexusWindows.exe.old-1"), profile.Folders));
        var live = RuntimeObservation.Observe(Windows, profile.Folders, table);
        Assert.False(live.Unknown);
        Assert.Equal(["3.20.13", "3.20.18"], live.Versions.Order());
        Assert.Equal(["3.20.13", "3.20.18"], live.Agents.Select(a => a.Version).Order());
        Assert.All(live.Agents, a => Assert.Equal("claude", a.Agent));

        // Claiming a version not older than the installed one without its bytes, or running outside the native folders,
        // attests nothing.
        Receipt(800, old, "3.20.18");
        Assert.True(RuntimeObservation.Observe(Windows, profile.Folders, table).Unknown);
        var stray = profile.Write(@"elsewhere\NexusWindows.exe", "engine 3.20.13");
        Receipt(800, stray, "3.20.13");
        table[0] = table[0] with { CommandLine = $"\"{stray}\" --mcp --agent claude", ExecutablePath = stray };
        Assert.True(RuntimeObservation.Observe(Windows, profile.Folders, table).Unknown);
    }

    [Fact]
    public void LoadedNativeAotRuntimeIsAttestedByItsExecutable()
    {
        // Native AOT: no NexusWindows.dll; the engine's receipt names the executable as the file holding its code.
        using var profile = new FakeProfile();
        var native = Path.Combine(profile.Root, ".nexus", "nexus-windows", "native", new string('a', 64));
        var engine = profile.Write(Path.Combine(native, "NexusWindows.exe"), "single-file engine");
        var digest = MaintenanceServices.Sha256(engine);
        var manifest = profile.Write(@".nexus\nexus-windows\installation.json", JsonSerializer.Serialize(new
        {
            NativeExecutable = engine, NativeArtifacts = new Dictionary<string, string> { ["NexusWindows.exe"] = digest },
        }));
        var birth = DateTime.UtcNow;
        profile.Write($@".nexus\status\runtime\windows-codex-800-{birth.Ticks}-session.json", JsonSerializer.Serialize(new
        {
            schema = 1, product = "windows", pid = 800, agent = "codex", state = "idle", processStartUtc = birth.ToString("O"),
            processStartTicks = birth.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture), executable = engine, assembly = engine, assemblySha256 = digest, version = "3.17.0",
        }));
        var stable = Path.Combine(profile.Root, ".nexus", "nexus-windows", "NexusWindows.exe");
        List<ProcessInfo> table =
        [
            new(800, 801, "NexusWindows.exe", $"\"{engine}\" --mcp --agent codex", engine, birth),
            new(801, 802, "NexusWindows.exe", "NexusWindows.exe --mcp --agent codex", stable, birth),
            new(802, 1, "codex.exe", "codex.exe app-server", @"C:\signed\codex.exe", birth),
        ];
        var live = RuntimeObservation.Observe(Windows, profile.Folders, table);
        Assert.Equal(["3.17.0"], live.Versions);
        Assert.False(live.Unknown);
        // A partial framework-dependent record (an assembly without its host files) attests nothing.
        File.WriteAllText(manifest, JsonSerializer.Serialize(new
        {
            NativeExecutable = engine, NativeArtifacts = new Dictionary<string, string> { ["NexusWindows.exe"] = digest, ["NexusWindows.dll"] = digest },
        }));
        live = RuntimeObservation.Observe(Windows, profile.Folders, table);
        Assert.Null(Assert.Single(live.Agents).Version);
        Assert.True(live.Unknown);
    }
    [Fact]
    public async Task UpdatePreservesRunningSessionsAndNeverReinstalls()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders);
        var maintainer = new Maintainer(services);
        // The conversation opened before the update keeps its attested older engine: installed, in use, not pending.
        Assert.Equal(0, await maintainer.RunAsync(current: true, force: false, TestContext.Current.CancellationToken));
        var row = Row(profile);
        Assert.Equal(("installed-in-use", false), (row.GetProperty("state").GetString(), row.GetProperty("activationPending").GetBoolean()));
        Assert.Single(Status(profile).GetProperty("products").EnumerateArray());
        Assert.Equal(("3.9.5", "3.9.4"), (row.GetProperty("installedVersion").GetString(), row.GetProperty("loadedVersions")[0].GetString()));
        Assert.Equal((1, 1), (services.Installs, services.PluginRefresh));
        Assert.Equal("codex", Assert.Single(services.RunInstallerTargets));
        Assert.Equal(JsonValueKind.Null, row.GetProperty("log").ValueKind);
        Assert.EndsWith(".ok.log", Assert.Single(Directory.EnumerateFiles(MaintenanceUpdates.InstallerLogFolder(profile.Folders))));
        Assert.DoesNotContain("NexusSystem", services.Downloads);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(1, services.Installs);  // the next run reinstalls nothing

        services.Loaded = "3.9.5";
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var route = Row(profile).GetProperty("profiles")[0];
        Assert.Equal("runtime-verified", route.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, route.GetProperty("guideLoaded").ValueKind);

        // The hourly pause after an hourly run (a current run's receipt does not postpone it): no network, the
        // receipt kept as observed.
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        var saved = File.ReadAllText(MaintenanceUpdates.StatusPath(profile.Folders));
        var downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(downloads, services.Downloads.Count);
        Assert.Equal(saved, File.ReadAllText(MaintenanceUpdates.StatusPath(profile.Folders)));

        services.PluginVersion = "3.9.4";
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Contains("distribution remains pending", Row(profile).GetProperty("profiles")[0].GetProperty("reason").GetString());
        services.PluginVersion = "3.9.5";
        profile.Write(@".nexus\nexussystem.json", """{"skip":["windows","claude-code"]}""");
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Empty(Status(profile).GetProperty("products").EnumerateArray());
        File.Delete(LocalSettings.FilePath(profile.Folders));
    }

    [Fact]
    public async Task InterruptedRunIsNeverLeftCheckingAndIsResumed()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.5" };
        var maintainer = new Maintainer(services);
        // A run stopped mid-way by the task's time limit (07/11/2026): its receipt stayed "checking" for the hour.
        using (var stopped = new CancellationTokenSource())
        {
            stopped.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => maintainer.RunAsync(true, false, stopped.Token));
        }
        var status = Status(profile);
        Assert.Equal("failed", status.GetProperty("state").GetString());
        Assert.True(status.GetProperty("retryable").GetBoolean());
        Assert.Contains("stopped before its end", status.GetProperty("message").GetString());

        // A process killed outright writes nothing more: the next run (it holds the lock) names and resumes it.
        services.WriteStatus(new MaintenanceReceipt { CheckedAt = DateTimeOffset.Parse("2026-11-07T19:52:04Z", System.Globalization.CultureInfo.InvariantCulture) });
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        status = Status(profile);
        Assert.Equal("success", status.GetProperty("state").GetString());
        Assert.Contains("previous run (started 2026-11-07T19:52:04", status.GetProperty("message").GetString());
        Assert.Contains("interrupted before its end; this run resumed it", status.GetProperty("message").GetString());
        // Once finished, the next run has nothing to resume.
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.DoesNotContain("interrupted", Status(profile).GetProperty("message").GetString());
    }

    [Fact]
    public void CommandLinesNeverWaitForeverAndSayWhyTheyFailed()
    {
        var system = Environment.SystemDirectory;
        // Standard input is closed, never inherited: a program reading it ends at once.
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var sorted = MaintenanceServices.Run(Path.Combine(system, "sort.exe"), [], timeout: TimeSpan.FromSeconds(30));
        Assert.Equal(0, sorted.Code);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20));
        // A command still running at its limit is stopped, with its children, and reported.
        watch.Restart();
        var stuck = Assert.Throws<TimeoutException>(() =>
            MaintenanceServices.Run(Path.Combine(system, "cmd.exe"), ["/c", "echo Refreshing marketplace cache& ping -n 60 127.0.0.1 >nul"], timeout: TimeSpan.FromSeconds(2)));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30));
        Assert.Contains("cmd.exe /c", stuck.Message);
        Assert.Contains("was stopped. Its last output: Refreshing marketplace cache", stuck.Message);
        // A failure carries the command's own last error line.
        var failed = MaintenanceServices.Run(Path.Combine(system, "cmd.exe"), ["/c", "echo progress& echo Plugin not found in marketplace 1>&2& exit /b 3"]);
        Assert.Equal("exit code 3: Plugin not found in marketplace", MaintenanceServices.Explain(failed));
        Assert.Equal("exit code 1: last output", MaintenanceServices.Explain((1, "first\nlast output\n\n", "")));
        Assert.Equal("exit code 1", MaintenanceServices.Explain((1, "", " ")));
    }

    [Fact]
    public async Task RepositoryAndUnknownEnginesAreObservedNeverReplaced()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.4" };
        services.Sources["windows"] = "repository";
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal((0, 1), (services.Installs, services.PluginRefresh));
        Assert.Empty(services.Downloads);
        var row = Row(profile);
        Assert.Equal(("kept", "3.9.5", "3.9.4", "3.9.4"), (row.GetProperty("state").GetString(), row.GetProperty("publishedVersion").GetString(),
            row.GetProperty("installedVersion").GetString(), row.GetProperty("loadedVersions")[0].GetString()));
        services.Sources["windows"] = "unknown";
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(0, services.Installs);
        Assert.StartsWith("Installation provenance is unknown", Row(profile).GetProperty("message").GetString());

        // A Browser repository build: its public catalogue plugin is refreshed, its engine never replaced or retried.
        File.WriteAllText(profile.Folders.CodexConfig, "[plugins.\"nexus-browser@nexus-plugins\"]\nenabled=true");
        services.Installed = new() { ["browser"] = "2.33.4" };
        services.Sources["browser"] = "repository";
        (services.Loaded, services.PluginVersion) = ("2.33.4", "2.33.5");
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("kept", Row(profile).GetProperty("state").GetString());
        services.Loaded = "2.33.3";
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.False(Row(profile).GetProperty("retryable").GetBoolean());
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(0, services.Installs);
        Assert.Empty(services.Downloads);
    }

    // 2026-12-02 to 12-13: NexusWindows, installed and current but used by no AI app, ended "pending" at every run
    // ("no running connection has attested activation yet"): nothing runs, so nothing waits for a reload.
    [Fact]
    public async Task AnInstalledProductThatNothingRunsIsCurrentNotPending()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { NothingRuns = true };
        services.Installed["windows"] = "3.9.5";
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var row = Row(profile);
        Assert.Equal(("success", false, false), (row.GetProperty("state").GetString(), row.GetProperty("activationPending").GetBoolean(), row.GetProperty("retryable").GetBoolean()));
        Assert.Equal("Published version installed; no running connection, the next one loads it.", row.GetProperty("message").GetString());
        var route = row.GetProperty("profiles")[0];
        Assert.Equal(("unknown", false), (route.GetProperty("state").GetString(), route.GetProperty("activationPending").GetBoolean()));
        Assert.Equal(0, services.Installs);
        // An older engine still running under the AI app is said, never hidden: installed, in use until its restart.
        (services.NothingRuns, services.Loaded) = (false, "3.9.4");
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("installed-in-use", Row(profile).GetProperty("state").GetString());
    }

    // 2026-12-18: NexusWindows 3.20.18 installed, five conversations opened before the update kept 3.20.13, 3.20.17 or
    // 3.20.18, and the receipt said "pending" (activation pending): the AIs took that normal wait for a fault. Only what
    // is not known (an unattested engine, a version no conversation accounts for) stays pending.
    [Fact]
    public async Task ConversationsKeepingAnOlderVersionAreInstalledInUseNotPending()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders);
        services.Installed["windows"] = "3.9.5";
        var maintainer = new Maintainer(services);

        services.Engines = new(["3.9.3", "3.9.4", "3.9.5"], false,
        [
            new("codex", "3.9.3", null), new("codex", "3.9.3", null), new("codex", "3.9.3", null),
            new("codex", "3.9.4", null), new("codex", "3.9.5", null),
        ]);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var status = Status(profile);
        Assert.Equal(("success", false, false), (status.GetProperty("state").GetString(), status.GetProperty("activationPending").GetBoolean(),
            status.GetProperty("retryable").GetBoolean()));
        var row = Row(profile);
        Assert.Equal(("installed-in-use", false, false), (row.GetProperty("state").GetString(), row.GetProperty("activationPending").GetBoolean(),
            row.GetProperty("retryable").GetBoolean()));
        Assert.Equal("Published version installed; 3 Codex conversations keep 3.9.3, 1 Codex conversation keeps 3.9.4: the installed version applies when they restart. Nothing to do.",
            row.GetProperty("message").GetString());
        var route = row.GetProperty("profiles")[0];
        Assert.Equal(("installed-in-use", false), (route.GetProperty("state").GetString(), route.GetProperty("activationPending").GetBoolean()));
        Assert.Contains("3 Codex conversations keep 3.9.3", route.GetProperty("reason").GetString());
        Assert.Equal(0, services.Installs);  // never a reason to reinstall
        Assert.Contains("\"installed-in-use\"", File.ReadAllText(MaintenanceUpdates.HistoryPath(profile.Folders)));

        // An engine that is not attested stays pending, even beside known older ones.
        services.Engines = new(["3.9.3"], true, [new("codex", "3.9.3", null), new("codex", null, null)]);
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        row = Row(profile);
        Assert.Equal(("pending", true), (row.GetProperty("state").GetString(), row.GetProperty("activationPending").GetBoolean()));
        Assert.Equal("pending", row.GetProperty("profiles")[0].GetProperty("state").GetString());

        // A version newer than the installed one is not explained by a restart: pending.
        services.Engines = new(["3.9.6"], false, [new("codex", "3.9.6", null)]);
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("pending", Row(profile).GetProperty("state").GetString());

        // Every conversation on the installed version: success.
        services.Engines = new(["3.9.5"], false, [new("codex", "3.9.5", null)]);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("success", Row(profile).GetProperty("state").GetString());
        Assert.Equal("runtime-verified", Row(profile).GetProperty("profiles")[0].GetProperty("state").GetString());
    }

    [Fact]
    public void InUseNamesEachAiAppAndVersionKept()
    {
        Assert.Equal("3 Claude conversations keep 3.20.13, 1 Claude conversation keeps 3.20.17, 1 Antigravity conversation keeps 3.20.17",
            Maintainer.InUse(
            [
                new("antigravity", "3.20.17", null), new("claude", "3.20.17", null), new("claude", "3.20.13", null),
                new("claude", "3.20.13", null), new("claude", "3.20.18", null), new("claude", "3.20.13", null),
            ], "3.20.18"));
    }

    // NexusBrowser with Chrome closed counted as an unattested extension: "pending", retryable, and its installer run
    // again every hour (111 times until 2026-12-13), Browser alternating pending and success with Chrome open or closed.
    [Fact]
    public void ChromeClosedIsNoUnattestedExtension()
    {
        using var profile = new FakeProfile();
        var exe = profile.Write(@"AppData\Local\NexusBrowser\versions\f\NexusBrowser.exe", "engine");
        profile.Write(@"AppData\Local\NexusBrowser\current.json", JsonSerializer.Serialize(new { exe, fingerprint = "f1" }));
        profile.Write(@".nexus\nexus-browser\bridge-token", "secret-token\n");
        var status = "";
        var port = 20000 + Random.Shared.Next(20000);
        using var listener = new System.Net.HttpListener();
        listener.Prefixes.Add($"http://localhost:{port}/");
        listener.Start();
        _ = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                System.Net.HttpListenerContext context;
                try { context = await listener.GetContextAsync(); } catch (System.Net.HttpListenerException) { return; } catch (ObjectDisposedException) { return; }
                var (code, body) = context.Request.Url!.AbsolutePath switch
                {
                    "/health" => (200, """{"status":"ok","service":"nexus-browser","version":"2.40.7","pid":10,"fingerprint":"f1"}"""),
                    "/api/status" => (200, status),
                    _ => (503, "{}"),  // no extension answers the ping
                };
                context.Response.StatusCode = code;
                await context.Response.OutputStream.WriteAsync(System.Text.Encoding.UTF8.GetBytes(body), TestContext.Current.CancellationToken);
                context.Response.Close();
            }
        }, TestContext.Current.CancellationToken);
        var saved = (RuntimeObservation.DaemonApi, BrowserBridge.Api);
        (RuntimeObservation.DaemonApi, BrowserBridge.Api) = ($"http://localhost:{port}", $"http://localhost:{port}");
        try
        {
            List<ProcessInfo> processes = [new(10, 1, "NexusBrowser.exe", $"\"{exe}\" --http 16182", exe, null), new(11, 1, "NexusBrowser.exe", $"\"{exe}\" --bridge", exe, null)];
            string Bridge(string chrome, int clients = 0) => $$"""{"status":"online","version":"2.40.7","fingerprint":"f1","pid":11,"connected_clients":{{clients}}{{chrome}}}""";
            status = Bridge(""","chrome_running":false""");
            var closed = RuntimeObservation.Observe(Browser, profile.Folders, processes);
            Assert.Equal("2.40.7", Assert.Single(closed.Versions));
            Assert.False(closed.Unknown);
            Assert.StartsWith("Chrome is closed", closed.Absent);
            // Chrome open without its extension connected: the extension stays unattested.
            status = Bridge(""","chrome_running":true""");
            var open = RuntimeObservation.Observe(Browser, profile.Folders, processes);
            Assert.Equal((true, null), (open.Unknown, open.Absent));
            // An older bridge that does not say: the process list answers.
            status = Bridge("");
            Assert.False(RuntimeObservation.Observe(Browser, profile.Folders, processes).Unknown);
            Assert.True(RuntimeObservation.Observe(Browser, profile.Folders, [.. processes, new(12, 1, "chrome.exe", "chrome.exe", null, null)]).Unknown);
        }
        finally { (RuntimeObservation.DaemonApi, BrowserBridge.Api) = saved; listener.Stop(); }
    }

    // 2026-12-22, PCs just restarted: the daemon runs, the bridge (started on demand) does not, Chrome is closed. That was
    // an unattested bridge: exit code 2 at sign-in, then NexusBrowser reinstalled at the version it already had.
    [Fact]
    public async Task AStoppedBridgeWithChromeClosedIsNothingToAttestNorToReinstall()
    {
        using var profile = CodexProfile("[plugins.\"nexus-browser@nexus-plugins\"]\nenabled=true");
        var exe = profile.Write(@"AppData\Local\NexusBrowser\versions\f\NexusBrowser.exe", "engine");
        profile.Write(@"AppData\Local\NexusBrowser\current.json", JsonSerializer.Serialize(new { exe, fingerprint = "f1" }));
        profile.Write(@".nexus\nexus-browser\bridge-token", "secret-token\n");
        var port = 20000 + Random.Shared.Next(20000);
        using var daemon = new System.Net.HttpListener();
        daemon.Prefixes.Add($"http://localhost:{port}/");
        daemon.Start();
        _ = Task.Run(async () =>
        {
            while (daemon.IsListening)
            {
                System.Net.HttpListenerContext context;
                try { context = await daemon.GetContextAsync(); } catch (System.Net.HttpListenerException) { return; } catch (ObjectDisposedException) { return; }
                // Only the daemon answers; the bridge's own address never does.
                var health = context.Request.Url!.AbsolutePath == "/health";
                context.Response.StatusCode = health ? 200 : 503;
                await context.Response.OutputStream.WriteAsync(System.Text.Encoding.UTF8.GetBytes(health
                    ? """{"status":"ok","service":"nexus-browser","version":"2.33.5","pid":10,"fingerprint":"f1"}""" : "{}"), TestContext.Current.CancellationToken);
                context.Response.Close();
            }
        }, TestContext.Current.CancellationToken);
        var saved = (RuntimeObservation.DaemonApi, BrowserBridge.Api);
        (RuntimeObservation.DaemonApi, BrowserBridge.Api) = ($"http://localhost:{port}", $"http://localhost:{port}");
        try
        {
            ProcessInfo http = new(10, 1, "NexusBrowser.exe", $"\"{exe}\" --http 16182", exe, null);
            LoadedEngines Seen(params ProcessInfo[] processes) => RuntimeObservation.Observe(Browser, profile.Folders, processes);
            var stopped = Seen(http);
            Assert.Equal("2.33.5", Assert.Single(stopped.Versions));
            Assert.False(stopped.Unknown);
            Assert.StartsWith("NexusBrowser's bridge is stopped and Chrome is closed", stopped.Absent);
            // Nothing at all runs, the daemon included (its answer names a process that is not there).
            Assert.Equal((0, false), (Seen().Versions.Count, Seen().Unknown));

            // Still unattested: Chrome open without a bridge, a bridge that does not answer, a NexusBrowser.exe whose
            // role cannot be read, and a daemon that is not the installed engine.
            Assert.Equal((true, null), (Seen(http, new(12, 1, "chrome.exe", "", null, null)).Unknown, Seen(http, new(12, 1, "chrome.exe", "", null, null)).Absent));
            Assert.True(Seen(http, new(11, 1, "NexusBrowser.exe", $"\"{exe}\" --bridge", exe, null)).Unknown);
            Assert.True(Seen(http, new(11, 1, "NexusBrowser.exe", "", null, null)).Unknown);
            Assert.True(Seen(http with { ExecutablePath = exe + ".old" }).Unknown);

            // The whole run: a receipt left pending with Chrome open reinstalls nothing once Chrome is closed.
            var services = new FakeServices(profile.Folders)
            {
                Installed = new() { ["browser"] = "2.33.5" }, PluginVersion = "2.33.5",
                Engines = Seen(http, new(12, 1, "chrome.exe", "", null, null)),
            };
            var maintainer = new Maintainer(services);
            Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
            Assert.True(BrowserRow(profile).GetProperty("retryable").GetBoolean());
            services.Engines = stopped;
            Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
            var row = BrowserRow(profile);
            Assert.Equal(("success", false, 0), (row.GetProperty("state").GetString(), row.GetProperty("retryable").GetBoolean(), services.Installs));
            Assert.Contains("bridge is stopped", row.GetProperty("message").GetString());
        }
        finally { (RuntimeObservation.DaemonApi, BrowserBridge.Api) = saved; daemon.Stop(); }
    }

    // 2026-12-25: NexusBrowser 2.47.5 was released with the extension of 2.47.3. The running extension, the very one
    // shipped, was judged against the engine's number: "pending", and the installer again every three hours.
    [Fact]
    public async Task TheRunningExtensionIsComparedWithTheOneShippedWithTheEngine()
    {
        using var profile = CodexProfile("[plugins.\"nexus-browser@nexus-plugins\"]\nenabled=true");
        var exe = profile.Write(@"AppData\Local\NexusBrowser\versions\f\NexusBrowser.exe", "engine");
        profile.Write(@"AppData\Local\NexusBrowser\current.json", JsonSerializer.Serialize(new { exe, fingerprint = "f1" }));
        profile.Write(@".nexus\nexus-browser\bridge-token", "secret-token\n");
        const string manifest = @"AppData\Local\NexusBrowser\app\extension\manifest.json";
        var extension = "2.47.3";
        var port = 20000 + Random.Shared.Next(20000);
        using var listener = new System.Net.HttpListener();
        listener.Prefixes.Add($"http://localhost:{port}/");
        listener.Start();
        _ = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                System.Net.HttpListenerContext context;
                try { context = await listener.GetContextAsync(); } catch (System.Net.HttpListenerException) { return; } catch (ObjectDisposedException) { return; }
                var body = context.Request.Url!.AbsolutePath switch
                {
                    "/health" => """{"status":"ok","service":"nexus-browser","version":"2.47.5","pid":10,"fingerprint":"f1"}""",
                    "/api/status" => """{"status":"online","version":"2.47.5","fingerprint":"f1","pid":11,"connected_clients":1,"chrome_running":true}""",
                    _ => $$$"""{"success":true,"data":{"status":"pong","version":"{{{extension}}}"}}""",
                };
                await context.Response.OutputStream.WriteAsync(System.Text.Encoding.UTF8.GetBytes(body), TestContext.Current.CancellationToken);
                context.Response.Close();
            }
        }, TestContext.Current.CancellationToken);
        var saved = (RuntimeObservation.DaemonApi, BrowserBridge.Api);
        (RuntimeObservation.DaemonApi, BrowserBridge.Api) = ($"http://localhost:{port}", $"http://localhost:{port}");
        try
        {
            var old = exe.Replace(@"\f\", @"\e\", StringComparison.Ordinal);
            List<ProcessInfo> processes =
            [
                new(10, 1, "NexusBrowser.exe", $"\"{exe}\" --http 16182", exe, null), new(11, 1, "NexusBrowser.exe", $"\"{exe}\" --bridge", exe, null),
                new(12, 1, "chrome.exe", "chrome.exe", null, null),
                // The native host Chrome keeps open from the previous engine: it serves no AI connection, never counted.
                new(13, 12, "NexusBrowser.exe", $"\"{old}\" chrome-extension://abcdefghijklmnopabcdefghijklmnop/ --parent-window=0", old, null),
            ];
            var services = new FakeServices(profile.Folders) { Installed = new() { ["browser"] = "2.47.5" }, PluginVersion = "2.47.5" };
            services.Tags["NexusBrowser"] = "v2.47.5";
            async Task<(int Code, string? State, bool Retryable, string Loaded)> Run()
            {
                services.Engines = RuntimeObservation.Observe(Browser, profile.Folders, processes);
                Assert.False(services.Engines.Unknown);
                var code = await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken);
                var row = BrowserRow(profile);
                return (code, row.GetProperty("state").GetString(), row.GetProperty("retryable").GetBoolean(),
                    string.Join(',', row.GetProperty("loadedVersions").EnumerateArray().Select(v => v.GetString())));
            }

            // The shipped version cannot be read: the engine's number judges, as before.
            var pending = (2, "pending", true, "2.47.5,2.47.3");
            Assert.Equal(pending, await Run());
            foreach (var unreadable in new[] { "{ not json", "[]", """{"version":"next"}""" })
            {
                profile.Write(manifest, unreadable);
                Assert.Equal(pending, await Run());
            }

            // The shipped extension runs: success, and the receipt left pending above starts no installer.
            var installs = services.Installs;
            profile.Write(manifest, """{"version":"2.47.3"}""");
            Assert.Equal((0, "success", false, "2.47.5,2.47.3"), await Run());
            Assert.Equal(installs, services.Installs);

            // An extension really behind the shipped one (the Store's, late) is still waited for.
            extension = "2.47.2";
            Assert.Equal((2, "pending", true, "2.47.5,2.47.2"), await Run());
        }
        finally { (RuntimeObservation.DaemonApi, BrowserBridge.Api) = saved; listener.Stop(); }
    }

    // 2026-12-07 08:52: one unanswered connection to api.github.com failed the run, named only "(api.github.com:443)".
    [Fact]
    public async Task ATransientDownloadFailureIsRetriedAndNamedByItsUrl()
    {
        var pause = HttpRetry.Pause;
        HttpRetry.Pause = TimeSpan.FromMilliseconds(1);
        try
        {
            var url = new Uri("https://api.github.com/repos/pironjulien/NexusSystem/releases/latest");
            var calls = 0;
            Assert.Equal("ok", await HttpRetry.GetAsync(url, (_, _) => ++calls < 3 ? throw new HttpRequestException("no answer") : Task.FromResult("ok"), TestContext.Current.CancellationToken));
            Assert.Equal(3, calls);
            calls = 0;
            var error = await Assert.ThrowsAsync<HttpRequestException>(() => HttpRetry.GetAsync<string>(url, (_, _) => { calls++; throw new TaskCanceledException("timeout"); }, TestContext.Current.CancellationToken));
            Assert.Equal((3, $"GET {url} failed after 3 attempts: timeout"), (calls, error.Message));
            calls = 0;
            var missing = await Assert.ThrowsAsync<HttpRequestException>(() => HttpRetry.GetAsync<string>(url, (_, _) => { calls++; throw new HttpRequestException("gone", null, System.Net.HttpStatusCode.NotFound); }, TestContext.Current.CancellationToken));
            Assert.Equal((1, System.Net.HttpStatusCode.NotFound, $"GET {url} failed: gone"), (calls, missing.StatusCode, missing.Message));
        }
        finally { HttpRetry.Pause = pause; }
    }

    [Fact]
    public async Task ExclusionNetworkAndInstallerFailuresStayExplicit()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders);
        var maintainer = new Maintainer(services);
        Directory.CreateDirectory(MaintenanceUpdates.Root(profile.Folders));
        using (new FileStream(Path.Combine(MaintenanceUpdates.Root(profile.Folders), "maintenance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        services.NetworkFailure = true;
        Assert.Equal(1, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("failed", Status(profile).GetProperty("state").GetString());
        services.NetworkFailure = false;
        services.InstallerFailure = true;
        Assert.Equal(1, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var failed = Row(profile);
        var log = failed.GetProperty("log").GetString()!;
        Assert.Equal("failed", failed.GetProperty("state").GetString());
        Assert.EndsWith("installer exit code 1). Installer output: " + log, failed.GetProperty("message").GetString());
        Assert.Contains("fixture cause", File.ReadAllText(log));
        Assert.StartsWith(Path.Combine(MaintenanceUpdates.Root(profile.Folders), "logs"), log, StringComparison.OrdinalIgnoreCase);
        (services.InstallerFailure, services.InstallerThrows) = (false, true);
        Assert.Equal(1, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        services.InstallerThrows = false;
        profile.Write(@".nexus\nexussystem.json", """{"autoUpdate":false}""");
        var downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("disabled", Status(profile).GetProperty("state").GetString());
        Assert.Equal(downloads, services.Downloads.Count);
    }

    // 2026-11-30: Microsoft Defender quarantined NexusRelay's engine after its installation. The installed version is
    // the engine the product's own record names, never a newer folder a failed installation left behind, and an engine
    // that is gone is a failure in the receipt, not a product silently dropped from it.
    [Fact]
    public async Task TheInstalledEngineIsTheOneTheProductRecordsAndAMissingOneIsSaid()
    {
        using var profile = new FakeProfile();
        var real = new MaintenanceServices(profile.Folders);
        var relay = MaintenanceProduct.All.Single(p => p.Key == "relay");
        var android = MaintenanceProduct.All.Single(p => p.Key == "android");
        // A versioned executable to stand for the engines: this test process's own file.
        var sample = Environment.ProcessPath!;
        var version = System.Text.RegularExpressions.Regex.Match(System.Diagnostics.FileVersionInfo.GetVersionInfo(sample).ProductVersion ?? "", @"^\d+\.\d+\.\d+").Value;
        Assert.NotEqual("", version);
        string Engine(string relative)
        {
            var path = Path.Combine(profile.Root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.Copy(sample, path);
            return path;
        }

        // No record (an engine older than engine.txt): the unpacked engine, as before.
        var leftover = Engine(@"AppData\Local\NexusRelay\versions\00000000000000bb\NexusRelay.exe");
        Assert.Equal(version, real.InstalledVersion(relay));
        Assert.Null(real.MissingEngine(relay));
        // The record names an engine that is gone (quarantined): no installed version, whatever else is unpacked.
        var recorded = Path.Combine(profile.Root, @"AppData\Local\NexusRelay\versions\00000000000000aa\NexusRelay.exe");
        profile.Write(@".nexus\nexus-relay\engine.txt", "1.18.1|AppData\\Local\\NexusRelay\\versions\\00000000000000aa\\NexusRelay.exe\r\n");
        Assert.True(File.Exists(leftover));
        Assert.Null(real.InstalledVersion(relay));
        Assert.Equal(recorded, real.MissingEngine(relay));
        // The recorded engine is there: its own version.
        Engine(@"AppData\Local\NexusRelay\versions\00000000000000aa\NexusRelay.exe");
        Assert.Equal(version, real.InstalledVersion(relay));
        Assert.Null(real.MissingEngine(relay));
        // NexusAndroid's record is the path alone, relative to its own folder.
        profile.Write(@".nexus\nexus-android\engine.txt", "releases\\1.0.0\\NexusAndroid.exe\r\n");
        Assert.Null(real.InstalledVersion(android));
        Assert.Equal(Path.Combine(profile.Root, @".nexus\nexus-android\releases\1.0.0\NexusAndroid.exe"), real.MissingEngine(android));
        Engine(@".nexus\nexus-android\releases\1.0.0\NexusAndroid.exe");
        Assert.Equal(version, real.InstalledVersion(android));

        // The cycle: a product whose recorded engine is gone has a failed row naming the file.
        var services = new FakeServices(profile.Folders) { Found = [] };
        services.Installed.Clear();
        services.Missing["relay"] = recorded;
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        var row = Row(profile);
        Assert.Equal("relay", row.GetProperty("key").GetString());
        Assert.Equal("failed", row.GetProperty("state").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("installedVersion").ValueKind);
        Assert.Contains(recorded, row.GetProperty("message").GetString());
        Assert.Equal(0, services.Installs);
    }

    /// <summary>A product whose installer runs alone (NexusRelay): its engine was current, its plugin was never looked at.</summary>
    [Theory]
    [InlineData(true, "1.21.0", null, 0, "success")]      // the plugin files are current: no command line runs
    [InlineData(false, "1.21.0", null, 1, "success")]     // late: refreshed through the AI app
    [InlineData(false, "1.20.2", null, 1, "pending")]     // the catalogue does not pin the release yet
    [InlineData(false, null, null, 1, "pending")]
    [InlineData(false, "1.20.2", "another catalogue", 1, "success")]   // the user's own catalogue is preserved
    public async Task AnInstallerOnlyProductBringsItsLatePluginAlong(bool onDisk, string? plugin, string? kept, int refreshes, string state)
    {
        using var profile = CodexProfile("[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Found = ["codex"], PluginsOnDisk = onDisk, PluginVersion = plugin, KeptCatalogue = kept };
        services.Installed.Clear();
        services.Installed["relay"] = "1.21.0";
        services.Tags["NexusRelay"] = "v1.21.0";
        Assert.Equal(state == "pending" ? 2 : 0, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        var row = Row(profile);
        Assert.Equal("relay", row.GetProperty("key").GetString());
        Assert.Equal(state, row.GetProperty("state").GetString());
        Assert.Equal("1.21.0", row.GetProperty("installedVersion").GetString());
        Assert.Equal((0, refreshes), (services.Installs, services.PluginRefresh));
        if (state == "pending") Assert.Contains("codex still has plugin", row.GetProperty("message").GetString());
        // The receipt shows the route: a kept catalogue was invisible in it, to the release check too.
        var route = Assert.Single(row.GetProperty("profiles").EnumerateArray());
        Assert.Equal(("codex", "catalogue", kept is null ? "unknown" : "kept"),
            (route.GetProperty("key").GetString(), route.GetProperty("route").GetString(), route.GetProperty("state").GetString()));
    }

    [Theory]
    [InlineData(null, 2, "pending")]
    [InlineData("another catalogue", 0, "success")]
    public async Task AnHourlyRunAsksAnUnchangedCatalogueForALatePluginOnlyOnce(string? kept, int code, string state)
    {
        using var profile = CodexProfile("[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Found = ["codex"], PluginsOnDisk = false, PluginVersion = "1.20.2", KeptCatalogue = kept, Stamp = "catalogue 1" };
        services.Installed.Clear();
        services.Installed["relay"] = "1.21.0";
        services.Tags["NexusRelay"] = "v1.21.0";
        async Task<int> Refreshes(int expected, string expectedState)
        {
            if (File.Exists(MaintenanceUpdates.StatusPath(profile.Folders))) EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
            var before = services.PluginRefresh;
            Assert.Equal(expected, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
            Assert.Equal(expectedState, Row(profile).GetProperty("state").GetString());
            return services.PluginRefresh - before;
        }
        Assert.Equal(1, await Refreshes(code, state));
        var message = Row(profile).GetProperty("message").GetString();
        Assert.Equal(0, await Refreshes(code, state));
        Assert.Equal(0, await Refreshes(code, state));
        Assert.Equal(message, Row(profile).GetProperty("message").GetString());
        // The catalogue changes: asked at once, and the plugin follows.
        (services.Stamp, services.PluginVersion, services.KeptCatalogue) = ("catalogue 2", "1.21.0", null);
        Assert.Equal(1, await Refreshes(0, "success"));
        // Files that disappear with the same catalogue are refreshed at once.
        Assert.Equal(1, await Refreshes(0, "success"));
        services.PluginsOnDisk = true;
        Assert.Equal(0, await Refreshes(0, "success"));
    }

    [Fact]
    public async Task ADisabledOrUndeclaredPluginOfAnInstallerOnlyProductIsLeftAlone()
    {
        using var profile = CodexProfile("[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=false");
        var services = new FakeServices(profile.Folders) { PluginsOnDisk = false };
        services.Installed.Clear();
        services.Installed["relay"] = "1.21.0";
        services.Tags["NexusRelay"] = "v1.21.0";
        Assert.Equal(0, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(0, services.PluginRefresh);
    }

    // NexusAndroid and NexusRelay received the AI apps of the NexusWindows or NexusBrowser row before them, and every AI app
    // when neither is installed.
    [Theory]
    [InlineData(true, null, "codex", "antigravity")]
    [InlineData(false, null, "antigravity")]
    [InlineData(false, "antigravity", "")]
    public async Task AnInstallerOnlyProductIsGivenItsOwnAiApps(bool windows, string? skipped, params string[] expected)
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true\n[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=false");
        profile.Write(@".gemini\config\plugins\nexus-relay\plugin.json", "{}");
        if (skipped is not null) profile.Write(@".nexus\nexussystem.json", JsonSerializer.Serialize(new { skip = skipped }));
        var services = new FakeServices(profile.Folders) { Found = ["claude-code", "codex", "antigravity"] };
        if (!windows) services.Installed.Clear();
        else services.Loaded = "3.9.5";
        services.Installed["relay"] = "1.21.0";
        services.Tags["NexusRelay"] = "v1.21.1";
        if (!windows) profile.Write(@".codex\config.toml", "");
        Assert.Equal(0, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(expected, services.RunInstallerTargets);
    }

    // One AI app's configuration that cannot be read kept the engine of these products at its old version for all of them.
    [Theory]
    [InlineData("codex", "antigravity")]
    [InlineData("antigravity", "codex")]
    public async Task AnUnreadableAiAppNeverKeepsAnInstallerOnlyEngineOld(string unreadable, string other)
    {
        using var profile = CodexProfile(unreadable == "codex" ? "[plugins.\"nexus-relay@nexus-plugins\"\nenabled=true" : "[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=true");
        profile.Write(@".gemini\config\plugins\nexus-relay\plugin.json", "{}");
        if (unreadable == "antigravity") profile.Write(@".gemini\config\plugins\nexus-relay\mcp_config.json", "{ not json");
        var services = new FakeServices(profile.Folders) { Found = ["codex", "antigravity"] };
        services.Installed.Clear();
        services.Installed["relay"] = "1.21.0";
        services.Tags["NexusRelay"] = "v1.21.1";
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal([other], services.RunInstallerTargets);
        var row = Assert.Single(Status(profile).GetProperty("products").EnumerateArray());
        Assert.Equal(("relay", "failed", "1.21.1"), (row.GetProperty("key").GetString(), row.GetProperty("state").GetString(), row.GetProperty("installedVersion").GetString()));
        Assert.Contains($"{unreadable}: its configuration could not be read", row.GetProperty("message").GetString());
        if (unreadable == "antigravity") Assert.Equal("1.21.1", row.GetProperty("profiles")[0].GetProperty("pluginVersion").GetString());  // Codex's plugin was looked at

        // Same version, still unreadable: said again, nothing installed. Readable again: no longer failed, nothing to install.
        Assert.Equal(1, await Run());
        if (unreadable == "codex") profile.Write(@".codex\config.toml", "[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=true");
        else profile.Write(@".gemini\config\plugins\nexus-relay\mcp_config.json", "{}");
        Assert.Equal(0, await Run());
        Assert.Equal([other], services.RunInstallerTargets);

        Task<int> Run() => new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData("windows", false, 1)]
    [InlineData("windows", true, 1)]
    [InlineData("relay", false, 0)]  // current on disk: nothing runs
    [InlineData("relay", true, 1)]
    public async Task OnlyAForcedRunAddsCurrentPluginsAgain(string product, bool force, int refreshes)
    {
        using var profile = CodexProfile($"[plugins.\"nexus-{product}@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Found = ["codex"], NothingRuns = true };
        services.Installed.Clear();
        services.Installed[product] = "3.9.5";
        services.Tags["NexusRelay"] = "v3.9.5";
        Assert.Equal(0, await new Maintainer(services).RunAsync(true, force, TestContext.Current.CancellationToken));
        Assert.Equal(Enumerable.Repeat(force ? null : "3.9.5", refreshes), services.PluginsAt);
    }

    [Theory]
    [InlineData(false, "--current")]
    [InlineData(true, "--current", "--force")]
    public async Task AForcedRunStaysForcedInTheEngineThatTakesOver(bool force, params string[] arguments)
    {
        using var profile = CodexProfile("");
        var services = new FakeServices(profile.Folders) { Version = "1.6.36", EngineTag = "v1.6.37", EngineSha = new string('c', 64) };
        Assert.Equal(2, await new Maintainer(services).RunAsync(false, force, TestContext.Current.CancellationToken));
        Assert.Equal(arguments, services.EngineArguments);
    }

    // The plugin of the AI apps that can be read stayed late as long as another one could not be, whatever the engine's version.
    [Theory]
    [InlineData("relay")]
    [InlineData("windows")]
    public async Task AnUnreadableAiAppNeverKeepsTheOthersLate(string key)
    {
        using var profile = CodexProfile($"[plugins.\"nexus-{key}@nexus-plugins\"]\nenabled=true");
        var manifest = profile.Write($@".gemini\config\plugins\nexus-{key}\plugin.json", "{}");
        var config = profile.Write($@".gemini\config\plugins\nexus-{key}\mcp_config.json", "{ not json");
        var (repository, old, published) = key == "relay" ? ("NexusRelay", "1.21.1", "1.21.1") : ("NexusWindows", "3.9.4", "3.9.5");
        var services = new FakeServices(profile.Folders) { Found = ["codex", "antigravity"], PluginsOnDisk = false, PluginVersion = published, NothingRuns = true };
        services.Installed.Clear();
        services.Installed[key] = old;
        services.Tags[repository] = "v" + published;
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(1, services.PluginRefresh);
        var row = Assert.Single(Status(profile).GetProperty("products").EnumerateArray());
        Assert.Equal(("failed", published), (row.GetProperty("state").GetString(), row.GetProperty("installedVersion").GetString()));
        Assert.Contains("antigravity: its configuration could not be read", row.GetProperty("message").GetString());
        if (key == "windows") Assert.Equal(["codex"], services.RunInstallerTargets);
        Assert.True(File.Exists(manifest));
        File.WriteAllText(config, "{}");
        Assert.Equal(0, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
    }

    // A plugin still late while another AI app was unreadable was no longer said late, nor refreshed, once that one was repaired.
    [Fact]
    public async Task ARepairedAiAppHasItsPluginRefreshedFromTheSameCatalogue()
    {
        using var profile = CodexProfile("[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=true");
        profile.Write(@".gemini\config\plugins\nexus-relay\plugin.json", "{}");
        var config = profile.Write(@".gemini\config\plugins\nexus-relay\mcp_config.json", "{ not json");
        var services = new FakeServices(profile.Folders) { Found = ["codex", "antigravity"], PluginsOnDisk = false, PluginVersion = "1.20.2", Stamp = "catalogue 1" };
        services.Installed.Clear();
        services.Installed["relay"] = "1.21.0";
        services.Tags["NexusRelay"] = "v1.21.0";
        Assert.Equal(1, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
        File.WriteAllText(config, "{}");
        File.WriteAllText(MaintenanceUpdates.RequestedPath(profile.Folders), "");
        Assert.Equal(2, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(2, services.PluginRefresh);
    }

    [Fact]
    public async Task AVersionFileBeingReplacedFailsItsProductAlone()
    {
        using var profile = new FakeProfile();
        var services = new FakeServices(profile.Folders) { Found = [], Installed = { ["free"] = "1.0.0" }, Replacing = "keypad" };
        services.Installed.Remove("windows");
        services.Tags["NexusFree"] = "v1.0.0";
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        var rows = Status(profile).GetProperty("products").EnumerateArray().Select(r => (r.GetProperty("key").GetString(), r.GetProperty("state").GetString()));
        Assert.Equal([("keypad", "failed"), ("free", "success")], rows);
    }

    const string LogiLogs = @"AppData\Local\Logi\LogiPluginService\Logs\plugin_logs\";

    static void KeypadRecorded(FakeProfile profile, string version, DateTimeOffset at, string edition = "installed by get.ps1") => profile.Write(@".nexus\status\keypad.json",
        JsonSerializer.Serialize(new { product = "keypad", version, state = "idle", checked_at = at.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", System.Globalization.CultureInfo.InvariantCulture), message = edition }));

    static string KeypadLogged(FakeProfile profile, bool loaded, string version, DateTimeOffset at)
    {
        var time = at.LocalDateTime.ToString("yyyy-MM-ddTHH-mm-ss-fff", System.Globalization.CultureInfo.InvariantCulture);
        return profile.Write(LogiLogs + (loaded ? "NexusKeypad.log" : "Disabled.log"),
            $"{time} |   2 | INFO  | Plugin 'NexusKeypad' enabled '{loaded}' version '{version}' loaded from 'C:\\Plugins\\NexusKeypad' in 255 ms\n{time} |   2 | INFO  | 0 event sources and 0 events added\n");
    }

    // 2026-12-21: NexusKeypad 1.12.1 then 1.12.2 were "installed" while Logi Options+ awaited the user's approval and the
    // keypad showed only yellow triangles; the run after the installer's exit code 3 found equal versions: "success".
    [Fact]
    public async Task KeypadStaysPendingWithoutReinstallingUntilLogiLoadsIt()
    {
        using var profile = new FakeProfile();
        var now = DateTimeOffset.UtcNow;
        var services = new FakeServices(profile.Folders) { Found = [], KeypadExit = 3, Installed = new() { ["keypad"] = "1.12.1" } };
        services.Tags["NexusKeypad"] = "v1.12.2";
        KeypadLogged(profile, true, "1.12.1", now.AddHours(-2));
        services.AfterKeypadInstall = () => KeypadLogged(profile, false, "1.12.2", now.AddMinutes(-5));
        var maintainer = new Maintainer(services);
        for (var run = 0; run < 3; run++)
        {
            Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
            var row = Row(profile);
            Assert.Equal(("pending", true, "1.12.2"), (row.GetProperty("state").GetString(), row.GetProperty("activationPending").GetBoolean(), row.GetProperty("installedVersion").GetString()));
            Assert.Contains("Approuver et charger", row.GetProperty("message").GetString());
            Assert.Equal(JsonValueKind.Null, row.GetProperty("log").ValueKind);
            Assert.Equal("pending", Status(profile).GetProperty("state").GetString());
            services.Logi = (true, run == 0);  // closing Logi Options+ does not approve anything
        }
        Assert.Equal(1, services.Installs);

        // Approved: the service logs the load; Disabled.log keeps its older refusal.
        KeypadLogged(profile, true, "1.12.2", now);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(("success", "Published version installed."), (Row(profile).GetProperty("state").GetString(), Row(profile).GetProperty("message").GetString()));
        Assert.Equal(1, services.Installs);

        // Any other exit code is still a failed update.
        (services.KeypadExit, services.Tags["NexusKeypad"]) = (1, "v1.12.3");
        Assert.Equal(1, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("failed", Row(profile).GetProperty("state").GetString());
    }

    // 2026-12-29: the keypad ran 1.12.9 and its row said "success" while Claude kept the 1.12.8 plugin: no route was read.
    [Fact]
    public async Task KeypadsPluginIsFollowedInTheAiAppsThatHaveIt()
    {
        using var profile = CodexProfile("[plugins.\"nexus-keypad@nexus-plugins\"]\nenabled=true");
        var now = DateTimeOffset.UtcNow;
        var services = new FakeServices(profile.Folders)
        {
            Found = ["codex", "antigravity"], Installed = new() { ["keypad"] = "1.12.9" }, PluginsOnDisk = false, PluginVersion = "1.12.8", Stamp = "catalogue 1",
        };
        services.Tags["NexusKeypad"] = "v1.12.9";
        KeypadLogged(profile, false, "1.12.9", now.AddMinutes(-5));
        async Task<(string? State, string Message)> Run()
        {
            if (File.Exists(MaintenanceUpdates.StatusPath(profile.Folders))) EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
            await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken);
            var row = Row(profile);
            var route = Assert.Single(row.GetProperty("profiles").EnumerateArray());
            Assert.Equal(("codex", "catalogue"), (route.GetProperty("key").GetString(), route.GetProperty("route").GetString()));
            return (row.GetProperty("state").GetString(), row.GetProperty("message").GetString()!);
        }
        // Neither approved nor pinned: both are said.
        var (state, message) = await Run();
        Assert.Equal(("pending", 1), (state, services.PluginRefresh));
        Assert.Contains("Approuver et charger", message);
        Assert.Contains("codex still has plugin 1.12.8", message);
        // A plugin command that fails does not hide the approval.
        services.PluginFailure = "fixture: no signed CLI";
        services.Stamp = "catalogue 1b";
        (state, message) = await Run();
        Assert.Equal("failed", state);
        Assert.Contains("Approuver et charger", message);
        Assert.Contains("no signed CLI", message);
        (services.PluginFailure, services.PluginRefresh) = (null, 0);
        Assert.Equal("pending", (await Run()).State);
        // Approved while the catalogue has not moved: the plugin alone is still waited for, and no command line runs.
        KeypadLogged(profile, true, "1.12.9", now);
        (state, message) = await Run();
        Assert.Equal(("pending", 1), (state, services.PluginRefresh));
        Assert.StartsWith("Published version installed; codex still has plugin 1.12.8", message);
        // Pinned: the plugin follows.
        (services.Stamp, services.PluginVersion) = ("catalogue 2", "1.12.9");
        Assert.Equal(("success", "Published version installed."), await Run());
        Assert.Equal((2, 0), (services.PluginRefresh, services.Installs));
    }

    [Theory]
    [InlineData("true", "unknown", "catalogue")]
    [InlineData("false", "disabled", null)]
    [InlineData(null, "missing", null)]
    public void KeypadsPluginTurnedOffOrAbsentIsLeftAlone(string? enabled, string state, string? route)
    {
        using var profile = CodexProfile(enabled is null ? "" : $"[plugins.\"nexus-keypad@nexus-plugins\"]\nenabled={enabled}");
        if (enabled is not null) profile.Write(@".claude\settings.json", $$$"""{"enabledPlugins":{"nexus-keypad@nexus-plugins":{{{enabled}}}}}""");
        profile.Write(@".claude\plugins\installed_plugins.json", """{"plugins":{"nexus-keypad@nexus-plugins":[{"scope":"user","version":"1.12.8"}]}}""");
        var keypad = MaintenanceProduct.All.Single(p => p.Key == "keypad");
        var maintainer = new Maintainer(new FakeServices(profile.Folders));
        foreach (var ai in keypad.Followed) Assert.Equal((state, route), (maintainer.Profile(keypad, ai).State, maintainer.Profile(keypad, ai).Route));
        if (route is not null) Assert.Equal("1.12.8", maintainer.Profile(keypad, "claude-code").PluginVersion);
    }

    // The plugin's real manifest declares no server: Codex's files are current with their guide and hooks alone.
    [Fact]
    public void KeypadsCodexPluginIsCurrentWithoutAServer()
    {
        using var profile = CodexProfile("[plugins.\"nexus-keypad@nexus-plugins\"]\nenabled=true");
        const string root = @".codex\plugins\cache\nexus-plugins\nexus-keypad\1.12.9\";
        profile.Write(root + @".codex-plugin\plugin.json", """{"name":"nexus-keypad","version":"1.12.9","skills":"./skills/","hooks":{"hooks":{}}}""");
        var guide = profile.Write(root + @"skills\nexus-keypad\SKILL.md", "guide");
        var keypad = MaintenanceProduct.All.Single(p => p.Key == "keypad");
        List<MaintenanceRoute> routes = [new Maintainer(new FakeServices(profile.Folders)).Profile(keypad, "codex")];
        Assert.False(PluginMaintenance.Current(keypad, routes, "1.12.10", profile.Folders));
        Assert.True(PluginMaintenance.Current(keypad, routes, "1.12.9", profile.Folders));
        // NexusKeypad turns its own former connector off when it adopts the catalogue's: not this plugin's state.
        profile.Write(@".codex\config.toml", "[plugins.\"nexus-keypad@nexus-plugins\"]\nenabled=true\n[plugins.\"nexus-keypad@personal\"]\nenabled=false");
        Assert.True(PluginMaintenance.Current(keypad, routes, "1.12.9", profile.Folders));
        File.Delete(guide);
        Assert.False(PluginMaintenance.Current(keypad, routes, "1.12.9", profile.Folders));
    }

    // Equal versions, nothing recorded: a running Logi Options+ should have loaded it; a closed or absent one is no fault.
    [Theory]
    [InlineData(true, true, 2, "pending", "is running and has not loaded it")]
    [InlineData(true, false, 0, "success", "is not running or not installed")]
    [InlineData(false, false, 0, "success", "is not running or not installed")]
    public async Task KeypadWithoutAnyRecordIsReportedOnlyWhileLogiRuns(bool installed, bool running, int exit, string state, string message)
    {
        using var profile = new FakeProfile();
        var services = new FakeServices(profile.Folders) { Found = [], Logi = (installed, running), Installed = new() { ["keypad"] = "1.12.2" } };
        services.Tags["NexusKeypad"] = "v1.12.2";
        Assert.Equal(exit, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        var row = Row(profile);
        Assert.Equal((state, state == "pending"), (row.GetProperty("state").GetString(), row.GetProperty("activationPending").GetBoolean()));
        Assert.Contains(message, row.GetProperty("message").GetString());
        Assert.Equal(0, services.Installs);
    }

    // What the app shows, read live: nothing without the complete edition's package, then what Logi Options+ did with it.
    [Fact]
    public void InstalledKeypadLoadReadsTheInstalledPackage()
    {
        using var profile = new FakeProfile();
        var services = new LiveLogi(profile.Folders);
        KeypadLogged(profile, false, "1.12.2", DateTimeOffset.UtcNow.AddMinutes(-5));
        Assert.Null(services.InstalledKeypadLoad());
        var package = profile.Write(@"AppData\Local\Logi\LogiPluginService\Plugins\NexusKeypad\metadata\LoupedeckPackage.yaml", "name: NexusKeypad\nversion: 1.12.2\n");
        Assert.Equal(PluginLoad.Refused, services.InstalledKeypadLoad());
        using (new FileStream(package, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Assert.Null(services.InstalledKeypadLoad());
        KeypadLogged(profile, true, "1.12.2", DateTimeOffset.UtcNow);
        Assert.Equal(PluginLoad.Loaded, services.InstalledKeypadLoad());
    }

    sealed class LiveLogi(UserFolders folders) : MaintenanceServices(folders)
    {
        public override (bool Installed, bool Running) LogiPluginService() => (true, true);
    }

    [Fact]
    public void KeypadLoadFollowsTheNewestRecordOfTheInstalledVersion()
    {
        using var profile = new FakeProfile();
        var now = DateTimeOffset.UtcNow.AddHours(-1);
        var services = new FakeServices(profile.Folders);
        PluginLoad Load(bool installed = true, bool running = true)
        {
            services.Logi = (installed, running);
            return services.KeypadLoad("1.12.2");
        }

        profile.Write(@".nexus\status\keypad.json", "{ cut");
        Assert.Equal((PluginLoad.Unconfirmed, PluginLoad.NotRunning), (Load(), Load(running: false)));
        // Another version's load or refusal says nothing of this one, nor does a Marketplace edition's load of the same.
        KeypadLogged(profile, true, "1.12.1", now);
        var log = KeypadLogged(profile, false, "1.12.1", now);
        KeypadRecorded(profile, "1.12.2", now, "updated by Logi Options+");
        Assert.Equal((PluginLoad.Unconfirmed, PluginLoad.NotRunning), (Load(), Load(running: false)));
        // Refused, the service still holding its log; what an uninstalled Logi Options+ left behind is not reported.
        KeypadLogged(profile, false, "1.12.2", now);
        KeypadRecorded(profile, "1.12.2", now.AddMinutes(1), "updated by Logi Options+");
        using (new FileStream(log, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
            Assert.Equal((PluginLoad.Refused, PluginLoad.Refused, PluginLoad.NotRunning), (Load(), Load(running: false), Load(false, false)));
        // Loaded since: by the service's log, whatever another edition recorded, or by the plugin's own record.
        KeypadLogged(profile, true, "1.12.2", now.AddMinutes(1));
        Assert.Equal((PluginLoad.Loaded, PluginLoad.Loaded), (Load(), Load(running: false)));
        File.Delete(Path.Combine(profile.Root, LogiLogs, "NexusKeypad.log"));
        Assert.Equal(PluginLoad.Refused, Load());
        KeypadRecorded(profile, "1.12.2", now.AddMinutes(1));
        Assert.Equal(PluginLoad.Loaded, Load());
        // Kept off again at a later start.
        KeypadLogged(profile, true, "1.12.2", now.AddMinutes(1));
        KeypadLogged(profile, false, "1.12.2", now.AddMinutes(2));
        Assert.Equal(PluginLoad.Refused, Load());
        // The time zone changed since the refusal: its local time now reads hours after the load that followed it.
        File.Delete(Path.Combine(profile.Root, LogiLogs, "NexusKeypad.log"));
        KeypadLogged(profile, false, "1.12.2", now.AddHours(6));
        File.SetLastWriteTimeUtc(log, now.UtcDateTime);
        Assert.Equal(PluginLoad.Loaded, Load());
    }

    // 2026-11-30: the receipt's only message was "UnauthorizedAccess_IODenied_NoPathName". A file that cannot be
    // replaced is named, and a failure that is not the engine's own refusal carries its kind.
    [Fact]
    public void AFailureNamesItsFileAndItsKind()
    {
        using var profile = new FakeProfile();
        var destination = profile.Write("status.json", "old");
        var temporary = profile.Write("status.json.tmp", "new");
        using (new FileStream(destination, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var refused = Assert.Throws<IOException>(() => MaintenanceServices.Replace(temporary, destination));
            Assert.Contains(destination, refused.Message);
            Assert.StartsWith("IOException: Cannot replace", MaintenanceServices.Describe(refused));
        }
        MaintenanceServices.Replace(temporary, destination);
        Assert.Equal("new", File.ReadAllText(destination));
        Assert.False(File.Exists(temporary));
        Assert.Equal("refused as written", MaintenanceServices.Describe(new InvalidOperationException("refused as written")));
        Assert.Equal("UnauthorizedAccessException: UnauthorizedAccess_IODenied_NoPathName",
            MaintenanceServices.Describe(new UnauthorizedAccessException("UnauthorizedAccess_IODenied_NoPathName")));
    }

    [Fact]
    public async Task TheEngineReplacesItselfOnlyWithANewerOrEqualPublishedEngine()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Version = "1.6.40", EngineTag = "v1.6.36" };
        var maintainer = new Maintainer(services);
        Assert.Equal(2, await maintainer.RunAsync(false, true, TestContext.Current.CancellationToken));
        Assert.Contains("no downgrade", Status(profile).GetProperty("message").GetString());
        Assert.Null(services.InstalledEngine);

        (services.Version, services.EngineTag, services.EngineSha) = ("1.6.36", "v1.6.37", new string('c', 64));
        Assert.Equal(2, await maintainer.RunAsync(false, true, TestContext.Current.CancellationToken));  // the published engine's own verdict
        Assert.Equal((1, 0), (services.EngineRuns, services.Installs));
        Assert.Equal(MaintenanceUpdates.ExecutablePath(profile.Folders), services.InstalledEngine);
        Assert.Equal("1.6.37", Status(profile).GetProperty("latest").GetString());
        // The hand-over is one run: the receipt it leaves "checking" names the engine taking over, and that engine
        // (started with --current) does not report an interrupted run (seen on 2026-12-01, 1.12.0 to 1.12.1).
        Assert.Equal(("checking", "1.6.37"), (Status(profile).GetProperty("state").GetString(), Status(profile).GetProperty("handover").GetString()));
        Assert.Contains("takes over this cycle", Status(profile).GetProperty("message").GetString());
        (services.Version, services.OwnSha, services.Loaded) = ("1.6.37", new string('c', 64), "3.9.5");
        await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken);
        Assert.DoesNotContain("interrupted", Status(profile).GetProperty("message").GetString());
        Assert.False(Status(profile).TryGetProperty("handover", out _));
        // Another engine's hand-over left unfinished is still an interrupted run.
        services.WriteStatus(new MaintenanceReceipt { Handover = "1.6.38" });
        await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken);
        Assert.Contains("interrupted before its end", Status(profile).GetProperty("message").GetString());
        (services.Version, services.OwnSha, services.Loaded) = ("1.6.36", new string('a', 64), "3.9.4");
        services.Installed["windows"] = "3.9.4";

        services.EngineSha = services.OwnSha;  // the engine already is the published one: it maintains the products
        Assert.Equal(0, await maintainer.RunAsync(false, true, TestContext.Current.CancellationToken));
        Assert.Equal((1, 2), (services.EngineRuns, services.Installs));  // one more installer run, no engine run
    }

    // 2026-12-21: a published engine that Windows does not start (an antivirus removed it) or that crashes left the task
    // starting a dead file for good. The previous engine comes back, and that same file waits a day before a new try.
    [Theory]
    [InlineData("blocked", "Win32Exception")]
    [InlineData("crash", "0xC0000005")]
    [InlineData("hang", "did not finish")]
    public async Task APublishedEngineThatDoesNotRunIsReplacedByThePreviousOne(string failure, string said)
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders)
        {
            Loaded = "3.9.5", EngineTag = "v1.6.37", EngineSha = new string('c', 64),
            EngineFailure = failure switch { "blocked" => new System.ComponentModel.Win32Exception(225), "hang" => new TimeoutException("it did not finish"), _ => null },
            EngineCode = unchecked((int)0xC0000005), RestoreBusy = 3,
        };
        var maintainer = new Maintainer(services);
        Assert.Equal(1, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(services.OwnSha, Assert.Single(services.Restored));
        var receipt = Status(profile);
        Assert.Equal(("failed", "1.6.37"), (receipt.GetProperty("state").GetString(), receipt.GetProperty("refusedEngine").GetProperty("version").GetString()));
        Assert.Contains(said, receipt.GetProperty("message").GetString());
        Assert.Contains("engine 1.6.36 was put back", History(profile)[^1].GetProperty("message").GetString());

        // An offline run in between forgets nothing.
        services.NetworkFailure = true;
        EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
        Assert.Equal(1, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        services.NetworkFailure = false;
        Assert.Equal("1.6.37", Status(profile).GetProperty("refusedEngine").GetProperty("version").GetString());

        // The next runs maintain the products with the engine that works, say why, and do not take that file again.
        for (var run = 1; run <= 2; run++)
        {
            EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
            Assert.Equal(2, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
            Assert.Equal(1, services.EngineRuns);
            Assert.Equal("success", Row(profile).GetProperty("state").GetString());
            Assert.Contains("1.6.37 could not be installed or did not run on this PC", Status(profile).GetProperty("message").GetString());
        }

        // A day later, or at once with another file, it is tried again.
        (services.EngineFailure, services.EngineCode) = (null, 0);
        EditStatus(profile, s =>
        {
            s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O");
            s["refusedEngine"]!["at"] = DateTimeOffset.UtcNow.Add(-Maintainer.EngineRetryInterval).AddMinutes(-1).ToString("O");
        });
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(2, services.EngineRuns);
        Assert.Single(services.Restored);
    }

    // The same with Windows itself, not stand-ins: a file it cannot start, one whose execution is denied (what an
    // antivirus or an application control rule does), and one removed right after it took its place (a quarantine).
    [Theory]
    [InlineData("unstartable")]
    [InlineData("denied")]
    [InlineData("quarantined")]
    public async Task WindowsRefusingThePublishedEngineBringsThePreviousFileBack(string how)
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var engine = MaintenanceUpdates.ExecutablePath(profile.Folders);
        var working = File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "where.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(engine)!);
        File.WriteAllBytes(engine, working);
        var successor = how == "unstartable" ? "not a program"u8.ToArray() : File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "whoami.exe"));
        var services = new FakeServices(profile.Folders)
        {
            Loaded = "3.9.5", OwnSha = MaintenanceServices.Sha256(engine), EngineTag = "v1.6.37", RealSuccessor = successor,
            EngineSha = Convert.ToHexStringLower(SHA256.HashData(successor)),
            AfterPlacement = path =>
            {
                if (how == "quarantined") File.Delete(path);
                if (how != "denied") return;
                var file = new FileInfo(path);
                var access = file.GetAccessControl();
                access.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User!,
                    System.Security.AccessControl.FileSystemRights.ExecuteFile, System.Security.AccessControl.AccessControlType.Deny));
                file.SetAccessControl(access);
            },
        };
        Assert.Equal(1, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(working, File.ReadAllBytes(engine));  // the task starts a working engine again
        var receipt = Status(profile);
        Assert.Equal(("failed", "1.6.37"), (receipt.GetProperty("state").GetString(), receipt.GetProperty("refusedEngine").GetProperty("version").GetString()));
        Assert.Contains("Win32Exception", receipt.GetProperty("message").GetString());
        Assert.Contains("engine 1.6.36 was put back", receipt.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ABackupReadingTheLockIsNotALiveEngine()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders)
        {
            Loaded = "3.9.5", EngineTag = "v1.6.37", EngineSha = new string('c', 64), EngineFailure = new System.ComponentModel.Win32Exception(225),
        };
        var gate = Path.Combine(MaintenanceUpdates.Root(profile.Folders), "maintenance.lock");
        FileStream? backup = null;
        // The lock is read by another program when the dead engine is found out, and let go at the second attempt.
        services.OnEngineRun = () => backup = new FileStream(gate, FileMode.Open, FileAccess.Read, FileShare.Read);
        services.OnRestorePause = () => backup?.Dispose();
        Assert.Equal(1, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(services.OwnSha, Assert.Single(services.Restored));
        Assert.Equal("1.6.37", Status(profile).GetProperty("refusedEngine").GetProperty("version").GetString());
    }

    [Fact]
    public async Task WhatKilledRunsLeftIsRemovedByTheNextOne()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.5" };
        var orphan = profile.Write(@".nexus\nexussystem\maintenance\run-99999999\NexusSystem\get.ps1", "left by a killed run");
        var old = profile.Write(@".nexus\nexussystem\maintenance\NexusMaintenance.exe.99999999.tmp", "left by a power cut");
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-2));
        var fresh = profile.Write(@".nexus\nexussystem\maintenance\NexusMaintenance.exe.99999998.tmp", "an installation at work");
        var log = profile.Write(@".nexus\nexussystem\maintenance\logs\windows.log", "kept");
        Assert.Equal(0, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.False(Directory.Exists(Path.GetDirectoryName(Path.GetDirectoryName(orphan))));
        Assert.False(File.Exists(old));
        Assert.True(File.Exists(fresh) && File.Exists(log));
    }

    static readonly string[] EicarParts = ["X5O!P%@AP[4\\PZX54(P^)7CC)7}", "$EICAR-STANDARD-", "ANTIVIRUS-TEST-", "FILE!$H+H*"];

    // Microsoft Defender itself, with real-time protection on: the published engine is the harmless EICAR test file, which
    // every antivirus takes as soon as it is written. On a disposable CI machine only (defender.yml sets the variable):
    // on a real PC it would raise an alert. The text is assembled here, so no antivirus takes this source file.
    // "late": the verdict comes once the file is in place, as for NexusRelay on 2026-11-30 (an exclusion lifted then).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DefenderTakingThePublishedEngineLeavesTheWorkingOne(bool late)
    {
        if (Environment.GetEnvironmentVariable("NEXUS_DEFENDER_TEST") != "1") Assert.Skip("Runs in defender.yml only, on a disposable machine with Defender's real-time protection on.");
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var engine = MaintenanceUpdates.ExecutablePath(profile.Folders);
        var working = File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "where.exe"));
        Directory.CreateDirectory(Path.GetDirectoryName(engine)!);
        File.WriteAllBytes(engine, working);
        void Exclusion(string verb)
        {
            var (code, _, error) = MaintenanceServices.Run(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                ["-NoProfile", "-Command", $"$ErrorActionPreference = 'Stop'; {verb}-MpPreference -ExclusionPath '{profile.Root}'"]);
            Assert.True(code == 0, error);
        }
        var eicar = System.Text.Encoding.ASCII.GetBytes(string.Concat(EicarParts));
        if (late)
        {
            // An exclusion takes a moment to apply (2026-12-22: the file was still taken as it was written): it does once
            // a test file stays readable in the profile.
            Exclusion("Add");
            var left = 0;
            for (var i = 0; i < 60 && left < 4; i++)
            {
                var probe = Path.Combine(profile.Root, $"exclusion-{i}.txt");
                try
                {
                    File.WriteAllBytes(probe, eicar);
                    Thread.Sleep(500);
                    File.ReadAllBytes(probe);
                    left++;
                }
                catch (IOException) { left = 0; }
            }
            Assert.True(left == 4, "Defender never applied the exclusion: the late verdict could not be prepared.");
        }
        var services = new FakeServices(profile.Folders)
        {
            Loaded = "3.9.5", OwnSha = MaintenanceServices.Sha256(engine), EngineTag = "v1.6.37", RealSuccessor = eicar,
            EngineSha = Convert.ToHexStringLower(SHA256.HashData(eicar)),
            AfterPlacement = path =>
            {
                if (late) Exclusion("Remove");
                // Written and in place: the engine is started once Defender has blocked or removed it, a moment later.
                for (var i = 0; i < 120; i++)
                {
                    try { File.ReadAllBytes(path); }
                    catch (IOException) { return; }
                    Thread.Sleep(500);
                }
                Assert.Fail("Defender left the EICAR test file alone for a minute: nothing would be proved.");
            },
        };
        var code = await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken);
        Assert.Equal(working, File.ReadAllBytes(engine));
        var receipt = Status(profile);
        TestContext.Current.TestOutputHelper?.WriteLine($"exit code {code}: {receipt.GetProperty("message").GetString()}");
        Assert.Equal("1.6.37", receipt.GetProperty("refusedEngine").GetProperty("version").GetString());
        // Taken before it was in place: the same run goes on with the products; taken in place: it says so and fails.
        Assert.Equal(late ? 1 : 2, code);
        if (late) Assert.Contains("engine 1.6.36 was put back", receipt.GetProperty("message").GetString());

        // The next run maintains the products with the engine that works, and leaves that file alone.
        EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
        var runs = services.EngineRuns;
        Assert.Equal(2, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(runs, services.EngineRuns);
        Assert.Equal("success", Row(profile).GetProperty("state").GetString());
    }

    [Fact]
    public async Task AnEngineThatCannotBePlacedNeverStopsTheProductsMaintenance()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders)
        {
            Loaded = "3.9.5", EngineTag = "v1.6.37", EngineSha = new string('c', 64), PlacementFailure = new UnauthorizedAccessException("fixture: blocked"),
        };
        var maintainer = new Maintainer(services);
        Assert.Equal(2, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal((0, 1), (services.EngineRuns, services.Installs));  // NexusWindows was updated all the same
        Assert.Equal("success", Row(profile).GetProperty("state").GetString());
        Assert.Equal("1.6.37", Status(profile).GetProperty("refusedEngine").GetProperty("version").GetString());
        Assert.Contains("could not be installed", File.ReadAllText(MaintenanceUpdates.ErrorLogPath(profile.Folders)));

        services.PlacementFailure = null;
        EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
        Assert.Equal(2, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(0, services.EngineRuns);  // not again within the day
        services.EngineSha = new string('d', 64);  // another published file is taken at once
        EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
        await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken);
        Assert.Equal(1, services.EngineRuns);
    }

    // Until 1.12.19 every hourly run ran the AI apps' plugin commands with nothing new (20 s, and two minutes more each
    // time Codex downloaded its 240 MB remote catalogue again).
    [Fact]
    public async Task AnHourlyRunLeavesUnchangedPluginsAlone()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Installed = new() { ["windows"] = "3.9.5" }, Loaded = "3.9.5", Stamp = "catalogue 1" };
        var maintainer = new Maintainer(services);
        async Task<int> Refreshes(bool force = false)
        {
            if (File.Exists(MaintenanceUpdates.StatusPath(profile.Folders))) EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.ToString("O"));
            var before = services.PluginRefresh;
            Assert.Equal(0, await maintainer.RunAsync(false, force, TestContext.Current.CancellationToken));
            Assert.Equal("3.9.5", Row(profile).GetProperty("profiles")[0].GetProperty("pluginVersion").GetString());
            return services.PluginRefresh - before;
        }

        Assert.Equal(1, await Refreshes());
        Assert.Equal(0, await Refreshes());
        Assert.Equal(0, await Refreshes());  // the refresh stays known from one receipt to the next
        Assert.Equal(1, await Refreshes(force: true));
        Assert.Equal(0, await Refreshes());
        services.Stamp = "catalogue 2";
        Assert.Equal(1, await Refreshes());
        Assert.Equal(0, await Refreshes());
        services.PluginsOnDisk = false;
        Assert.Equal(1, await Refreshes());
        services.PluginsOnDisk = true;
        services.Stamp = null;  // GitHub does not answer: unknown is not unchanged
        Assert.Equal(1, await Refreshes());
        services.Stamp = "catalogue 2";
        Assert.Equal(1, await Refreshes());
        Assert.Equal(0, await Refreshes());
        EditStatus(profile, s => s["products"]![0]!["pluginsRefreshedAt"] = DateTimeOffset.UtcNow.Add(-Maintainer.PluginRefreshInterval).AddMinutes(-1).ToString("O"));
        Assert.Equal(1, await Refreshes());
        EditStatus(profile, s => s["products"]![0]!["profiles"]![0]!["state"] = "kept");  // the user's own catalogue is looked at again
        Assert.Equal(1, await Refreshes());
    }

    [Fact]
    public void PluginsAreCurrentOnlyWhenTheirFilesAreThePublishedVersion()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        const string cache = @".codex\plugins\cache\nexus-plugins\nexus-windows\3.9.5\";
        profile.Write(cache + @".codex-plugin\plugin.json", """{"name":"nexus-windows","version":"3.9.5","skills":"./skills/","mcpServers":"./.codex-mcp.json"}""");
        profile.Write(cache + ".codex-mcp.json", """{"mcpServers":{"nexus-windows":{"command":"cmd.exe"}}}""");
        var guide = profile.Write(cache + @"skills\nexus-windows\SKILL.md", "guide");
        var claude = Path.GetDirectoryName(profile.Write(@"claude-cache\skills\nexus-windows\SKILL.md", "guide"))!;
        claude = Path.GetFullPath(Path.Combine(claude, "..", ".."));
        void Claude(string version) => profile.Write(@".claude\plugins\installed_plugins.json",
            JsonSerializer.Serialize(new { plugins = new Dictionary<string, object> { ["nexus-windows@nexus-plugins"] = new[] { new { scope = "user", version, installPath = claude } } } }));
        Claude("3.9.5");
        MaintenanceRoute[] routes = [new() { Key = "codex", State = "unknown", Route = "catalogue" }, new() { Key = "claude-code", State = "unknown", Route = "catalogue" },
            new() { Key = "antigravity", State = "unknown", Route = "product" }];
        Assert.False(PluginMaintenance.Current(Windows, routes, "3.9.6", profile.Folders));
        Assert.All(routes, r => Assert.Null(r.PluginVersion));
        Assert.True(PluginMaintenance.Current(Windows, routes, "3.9.5", profile.Folders));
        Assert.Equal(["3.9.5", "3.9.5", null], routes.Select(r => r.PluginVersion));
        Claude("3.9.4");
        Assert.False(PluginMaintenance.Current(Windows, routes, "3.9.5", profile.Folders));
        Claude("3.9.5");
        File.Delete(guide);
        Assert.False(PluginMaintenance.Current(Windows, routes, "3.9.5", profile.Folders));
    }

    // Two and a half minutes every four hours stayed unexplained for weeks: the history had only the run's total.
    [Fact]
    public async Task TheHistorySaysWhichStepsTookTheTime()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.5" };
        services.DuringRun = () =>
        {
            services.Clock.Add("codex plugin add", 900);
            services.Clock.Add("codex plugin add", 1100);
            services.Clock.Add("release checks", 40);
        };
        Assert.Equal(0, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        var step = Assert.Single(History(profile)[^1].GetProperty("steps").EnumerateObject());
        Assert.Equal(("codex plugin add", 2000L), (step.Name, step.Value.GetInt64()));
        services.DuringRun = null;
        Assert.Equal(0, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.False(History(profile)[^1].TryGetProperty("steps", out _));  // nothing slow, nothing carried over
        Assert.Equal("codex plugin marketplace upgrade", CodexCommands.Name(["plugin", "marketplace", "upgrade", "nexus-plugins", "--json"]));
        Assert.Equal("codex plugin add", CodexCommands.Name(["plugin", "add", "nexus-windows@nexus-plugins", "--json"]));
    }

    [Fact]
    public async Task ATestReleaseIsTheLocalCatalogueAndThisVerifiedEngine()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var catalog = Path.Combine(profile.Root, "catalog");
        var engines = Path.Combine(profile.Root, "engines");
        profile.Write(@"catalog\.claude-plugin\marketplace.json", """{"metadata":{"version":"1.6.36"}}""");
        profile.Write(@"engines\SHA256SUMS.txt", $"{new string('a', 64)}  {MaintenanceServices.PublishedEngineName}\n");
        // The task's own command line (no --current, no --force): the published release is never consulted.
        var services = new FakeServices(profile.Folders) { TestRelease = new TestRelease(catalog, engines), EngineTag = "v1.6.35" };
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.DoesNotContain("NexusSystem", services.Downloads);
        Assert.Null(services.InstalledEngine);
        Assert.Equal(("1.6.36", "v1.6.36"), (Status(profile).GetProperty("latest").GetString(), Status(profile).GetProperty("catalogue").GetString()));
        Assert.StartsWith("Test release v1.6.36: catalogue " + catalog, Status(profile).GetProperty("message").GetString());
        Assert.Equal(1, services.Installs);

        // Verified by fingerprint: another engine, or a catalogue of another version, fails the cycle.
        File.Delete(MaintenanceUpdates.StatusPath(profile.Folders));
        services.OwnSha = new string('d', 64);
        Assert.Equal(1, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Contains("SHA-256 mismatch", Status(profile).GetProperty("message").GetString());
        (services.OwnSha, services.Version) = (new string('a', 64), "1.6.37");
        Assert.Equal(1, await maintainer.RunAsync(false, true, TestContext.Current.CancellationToken));
        Assert.Contains("not this engine's 1.6.37", Status(profile).GetProperty("message").GetString());
    }

    [Fact]
    public async Task ACodexCatalogueFromAnotherSourceIsKeptAndReportedNotFailed()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.5", KeptCatalogue = "Codex's catalogue comes from C:\\local: preserved." };
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var row = Row(profile);
        Assert.Equal("success", row.GetProperty("state").GetString());
        Assert.EndsWith("codex: Codex's catalogue comes from C:\\local: preserved.", row.GetProperty("message").GetString());
        var route = row.GetProperty("profiles")[0];
        Assert.Equal(("kept", false), (route.GetProperty("state").GetString(), route.GetProperty("activationPending").GetBoolean()));
    }

    [Fact]
    public void CodexCataloguesAreClassifiedBySource()
    {
        static (PluginMaintenance.CodexCatalogue, string?) Classify(string json, string? test = null) =>
            PluginMaintenance.ClassifyCodexCatalogue(JsonElement.Parse(json), test);
        Assert.Equal(PluginMaintenance.CodexCatalogue.Missing, Classify("""{"marketplaces":[{"name":"other"}]}""").Item1);
        Assert.Equal(PluginMaintenance.CodexCatalogue.Official,
            Classify("""{"marketplaces":[{"name":"nexus-plugins","marketplaceSource":{"sourceType":"git","source":"https://github.com/pironjulien/NexusSystem.git"}}]}""").Item1);
        const string local = """{"marketplaces":[{"name":"nexus-plugins","root":"D:\\a\\NexusSystem\\NexusSystem\\","marketplaceSource":{"sourceType":"local","source":"D:\\a\\NexusSystem\\NexusSystem"}}]}""";
        Assert.Equal((PluginMaintenance.CodexCatalogue.Other, @"D:\a\NexusSystem\NexusSystem"), Classify(local));
        Assert.Equal(PluginMaintenance.CodexCatalogue.TestCatalog, Classify(local, @"D:\a\NexusSystem\NexusSystem").Item1);
        Assert.Equal(PluginMaintenance.CodexCatalogue.Other, Classify(local, @"D:\elsewhere").Item1);
        Assert.Equal(PluginMaintenance.CodexCatalogue.Other,
            Classify("""{"marketplaces":[{"name":"nexus-plugins","marketplaceSource":{"sourceType":"git","source":"someone/fork"}}]}""", @"D:\a").Item1);
        Assert.Equal(PluginMaintenance.CodexCatalogue.Failed, Classify("""{"marketplaces":[{"name":"nexus-plugins"},{"name":"nexus-plugins"}]}""").Item1);
    }

    // Codex 0.178's own words when a file of the plugin's cache entry is open elsewhere (2026-12-16, reproduced).
    const string CodexBusy = "Error: failed to back up plugin cache entry: Accès refusé. (os error 5)\n\nCaused by:\n    0: failed to back up plugin cache entry: Accès refusé. (os error 5)\n    1: Accès refusé. (os error 5)\n";

    [Fact]
    public void ACodexCacheEntryInUseIsWaitedOutAndEveryFailureSaysWhy()
    {
        // Windows' real refusal: a folder holding a file open elsewhere cannot be renamed, which Codex does to set
        // the old entry aside. The holder lets go during the first wait, as the Codex app or an antivirus does.
        using var profile = new FakeProfile("cache\\3.20.9");
        var entry = Path.Combine(profile.Root, "cache", "3.20.9");
        File.WriteAllText(Path.Combine(entry, "SKILL.md"), "guide");
        using var holder = new FileStream(Path.Combine(entry, "SKILL.md"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var (log, waits) = (new List<string>(), new List<TimeSpan>());
        var codex = new CodexCommands("codex.exe", log.Add, _ =>
        {
            try { Directory.Move(entry, entry + ".bak"); Directory.Move(entry + ".bak", entry); return (0, "{}", ""); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return (1, "", CodexBusy); }
        }, wait => { waits.Add(wait); holder.Dispose(); });
        Assert.Equal(0, codex.Run(["plugin", "add", "nexus-windows@nexus-plugins", "--json"]).Code);
        Assert.Equal([TimeSpan.FromSeconds(1)], waits);
        Assert.Equal(["codex plugin add nexus-windows@nexus-plugins: exit code 1: failed to back up plugin cache entry: Accès refusé. (os error 5); a file of the Codex folder is in use, attempt 2 in 1 s"], log);

        // Still in use after every wait: the failure stands with Codex's own explanation; other failures are not retried.
        (log, waits) = ([], []);
        var calls = 0;
        var busy = new CodexCommands("codex.exe", log.Add, _ => { calls++; return (1, "", CodexBusy); }, waits.Add).Run(["plugin", "add", "x@nexus-plugins", "--json"]);
        Assert.Equal((5, 1), (calls, busy.Code));
        Assert.Equal(CodexCommands.BusyWaits, waits);
        Assert.Equal(5, log.Count);
        Assert.Equal("codex plugin add x@nexus-plugins: exit code 1: failed to back up plugin cache entry: Accès refusé. (os error 5)",
            CodexCommands.Describe(["plugin", "add", "x@nexus-plugins", "--json"], busy));
        (log, calls) = ([], 0);
        var offline = new CodexCommands("codex.exe", log.Add, _ => { calls++; return (1, "", "fatal: unable to access 'https://github.com/': Could not resolve host\n"); }, waits.Add)
            .Run(["plugin", "marketplace", "upgrade", "nexus-plugins", "--json"]);
        Assert.Equal(1, calls);
        Assert.Equal(["codex plugin marketplace upgrade nexus-plugins: exit code 1: fatal: unable to access 'https://github.com/': Could not resolve host"], log);
        Assert.False(CodexCommands.Busy((0, "", CodexBusy)));
    }

    // Every refresh added the plugin again, its version already right: Codex replaced its folder under open conversations.
    [Fact]
    public void ACodexPluginAlreadyAtThePublishedVersionIsNotAddedAgain()
    {
        using var profile = CodexProfile("[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=true");
        const string cache = @".codex\plugins\cache\nexus-plugins\nexus-relay\1.25.1\";
        profile.Write(cache + @".codex-plugin\plugin.json", """{"name":"nexus-relay","version":"1.25.1","skills":"./skills/","mcpServers":"./.codex-mcp.json"}""");
        profile.Write(cache + ".codex-mcp.json", """{"mcpServers":{"nexus-relay":{"url":"http://127.0.0.1:16181/mcp"}}}""");
        var guide = profile.Write(cache + @"skills\nexus-relay\SKILL.md", "guide");
        var added = 0;
        var codex = new CodexCommands(Path.Combine(profile.Root, "absent.exe"), null, arguments =>
        {
            Assert.Equal(["plugin", "add", "nexus-relay@nexus-plugins", "--json"], arguments);
            added++;
            return (0, JsonSerializer.Serialize(new { pluginId = "nexus-relay@nexus-plugins", installedPath = Path.Combine(profile.Root, cache) }), "");
        });
        string? Add(string? published, out string? version) => PluginMaintenance.CodexPlugin(codex, "nexus-relay", published, profile.Folders, new StepClock(), out version);
        Assert.Null(Add("1.25.1", out var version));
        Assert.Equal((0, "1.25.1"), (added, version));
        Assert.Null(Add("1.25.2", out version));  // a real update is never put off
        Assert.Equal((1, "1.25.1"), (added, version));
        Assert.Null(Add(null, out _));  // a test release, or a forced run
        Assert.Equal(2, added);
        File.Delete(guide);  // the right version, but not whole
        Assert.NotNull(Add("1.25.1", out _));
        Assert.Equal(3, added);
    }

    // The folder's name alone was believed: a manifest of another version or a file cut short was never repaired.
    [Theory]
    [InlineData(@".codex-plugin\plugin.json", """{"name":"nexus-relay","version":"1.25.0","skills":"./skills/","mcpServers":"./.codex-mcp.json"}""")]
    [InlineData(@".codex-plugin\plugin.json", """{"name":"nexus-relay","ver""")]
    [InlineData(@".codex-plugin\plugin.json", """{"name":"nexus-relay","version":"1.25.1","skills":"./skills/","mcpServers":"./.codex-mcp.json","hooks":"./hooks.json"}""")]
    [InlineData(".codex-mcp.json", "{}")]
    [InlineData(".codex-mcp.json", "")]
    [InlineData(".codex-mcp.json", """{"mcpServers":{"nexus-re""")]
    [InlineData(@"skills\nexus-relay\SKILL.md", "")]
    public void ACodexPluginThatIsNotWholeIsAddedAgain(string damaged, string content)
    {
        using var profile = CodexProfile("[plugins.\"nexus-relay@nexus-plugins\"]\nenabled=true");
        const string cache = @".codex\plugins\cache\nexus-plugins\nexus-relay\1.25.1\";
        void Whole()
        {
            profile.Write(cache + @".codex-plugin\plugin.json", """{"name":"nexus-relay","version":"1.25.1","skills":"./skills/","mcpServers":"./.codex-mcp.json"}""");
            profile.Write(cache + ".codex-mcp.json", """{"mcpServers":{"nexus-relay":{"url":"http://127.0.0.1:16181/mcp"}}}""");
            profile.Write(cache + @"skills\nexus-relay\SKILL.md", "guide");
        }
        Whole();
        profile.Write(cache + damaged, content);
        var added = 0;
        var codex = new CodexCommands(Path.Combine(profile.Root, "absent.exe"), null, _ =>
        {
            added++;
            Whole();
            return (0, JsonSerializer.Serialize(new { pluginId = "nexus-relay@nexus-plugins", installedPath = Path.Combine(profile.Root, cache) }), "");
        });
        Assert.Null(PluginMaintenance.CodexPlugin(codex, "nexus-relay", "1.25.1", profile.Folders, new StepClock(), out var version));
        Assert.Null(PluginMaintenance.CodexPlugin(codex, "nexus-relay", "1.25.1", profile.Folders, new StepClock(), out version));
        Assert.Equal((1, "1.25.1"), (added, version));
    }

    [Fact]
    public void ACodexPluginThatIsNotInstalledSaysWhatIsMissing()
    {
        using var profile = new FakeProfile();
        var folders = profile.Folders;
        var cache = Path.Combine(Path.GetDirectoryName(folders.CodexConfig)!, "plugins", "cache", "nexus-plugins", "nexus-windows", "3.20.9");
        string Answer(string path) => JsonSerializer.Serialize(new { pluginId = "nexus-windows@nexus-plugins", installedPath = path });
        Assert.Equal("its answer is not JSON", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", "WARNING: x", folders));
        Assert.Equal("it answered for other@nexus-plugins", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", """{"pluginId":"other@nexus-plugins"}""", folders));
        Assert.Equal("it named no installed folder", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", """{"pluginId":"nexus-windows@nexus-plugins"}""", folders));
        Assert.EndsWith("config.toml does not exist", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", Answer(cache), folders));
        Directory.CreateDirectory(Path.GetDirectoryName(folders.CodexConfig)!);
        File.WriteAllText(folders.CodexConfig, "[plugins.\"nexus-windows@nexus-plugins\"]\nenabled = false\n");
        Assert.EndsWith("config.toml has the plugin disabled, not enabled", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", Answer(cache), folders));
        File.WriteAllText(folders.CodexConfig, "[plugins.\"nexus-windows@nexus-plugins\"]\nenabled = true\n");
        Assert.Equal($"its folder {cache} does not exist", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", Answer(cache), folders));
        Directory.CreateDirectory(Path.Combine(cache, ".codex-plugin"));
        File.WriteAllText(Path.Combine(cache, ".codex-plugin", "plugin.json"), """{"name":"nexus-windows","skills":"./skills/","mcpServers":"./.codex-mcp.json"}""");
        Assert.EndsWith(@"skills\nexus-windows\SKILL.md is missing", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", Answer(cache), folders));
        Directory.CreateDirectory(Path.Combine(cache, "skills", "nexus-windows"));
        File.WriteAllText(Path.Combine(cache, "skills", "nexus-windows", "SKILL.md"), "guide");
        Assert.EndsWith(".codex-mcp.json is missing", PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", Answer(cache), folders));
        File.WriteAllText(Path.Combine(cache, ".codex-mcp.json"), "{}");
        Assert.Null(PluginMaintenance.CodexPluginAdded("nexus-windows@nexus-plugins", Answer(cache), folders));
        Assert.True(PluginMaintenance.CodexPluginInstalled("nexus-windows", folders));

        // Its version comes from those same files: a manifest without one is unknown, never taken as current.
        Assert.Null(PluginMaintenance.CodexPluginVersion(Answer(cache)));
        File.WriteAllText(Path.Combine(cache, ".codex-plugin", "plugin.json"), """{"name":"nexus-windows","version":"3.20.9","skills":"./skills/","mcpServers":"./.codex-mcp.json"}""");
        Assert.Equal("3.20.9", PluginMaintenance.CodexPluginVersion(Answer(cache)));
    }

    [Fact]
    public void TheCommandLineAcceptsTheTestReleaseOnlyWhole()
    {
        using var profile = new FakeProfile("catalog", "engines");
        var (catalog, engines) = (Path.Combine(profile.Root, "catalog"), Path.Combine(profile.Root, "engines"));
        Assert.True(MaintenanceOptions.TryParse([], out var plain));
        Assert.Equal(new MaintenanceOptions(false, false, null), plain);
        Assert.True(MaintenanceOptions.TryParse(["--current", "--force"], out var forced));
        Assert.Equal(new MaintenanceOptions(true, true, null), forced);
        Assert.True(MaintenanceOptions.TryParse(["--test-catalog", catalog + "\\", "--test-engines", engines], out var test));
        Assert.Equal(new TestRelease(catalog, engines), test.TestRelease);
        Assert.False(MaintenanceOptions.TryParse(["--test-catalog", catalog], out _));
        Assert.False(MaintenanceOptions.TryParse(["--test-catalog", catalog, "--test-engines", "relative"], out _));
        Assert.False(MaintenanceOptions.TryParse(["--test-catalog", catalog, "--test-engines", Path.Combine(profile.Root, "missing")], out _));
        Assert.False(MaintenanceOptions.TryParse(["--test-catalog", catalog, "--test-catalog", catalog, "--test-engines", engines], out _));
        Assert.False(MaintenanceOptions.TryParse(["--unknown"], out _));
    }

    [Fact]
    public async Task AFailingInstallerLeavesAReadableLog()
    {
        using var profile = new FakeProfile();
        var services = new MaintenanceServices(profile.Folders);
        var child = profile.Write("failing-installer.ps1",
            "param([switch]$UpdateOnly)\nWrite-Host ('host line '+$UpdateOnly)\nWrite-Output 'output line'\n[Console]::Error.WriteLine('stderr line')\nWrite-Error 'error line'\nexit 3\n");
        var log = services.InstallerLogPath("fixture");
        Assert.Equal(3, await services.RunInstallerAsync("Fixture maintenance", child, ["-UpdateOnly"], log, "codex", TestContext.Current.CancellationToken));
        var text = File.ReadAllText(log);
        foreach (var expected in new[] { "host line True", "output line", "stderr line", "error line", "Exit code: 3" }) Assert.Contains(expected, text);
        for (var i = 0; i < 25; i++) profile.Write(Path.Combine(Path.GetDirectoryName(log)!, $"old-{i}.log"), "old");
        services.InstallerLogPath("fixture");
        Assert.True(Directory.EnumerateFiles(Path.GetDirectoryName(log)!, "*.log").Count() <= 19);
    }

    // An installer had no time limit of its own: a stuck one held the whole run until the task's 30 minutes stopped it,
    // with no product named and the next ones never checked.
    [Fact]
    public async Task AStuckInstallerIsStoppedWithItsChildrenAndFailsAlone()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var child = profile.Write("stuck-installer.ps1",
            "param([switch]$UpdateOnly)\n$child = Start-Process ping.exe '-n 300 127.0.0.1' -NoNewWindow -PassThru\nWrite-Output \"child=$($child.Id)\"\nStart-Sleep 300\n");
        var services = new FakeServices(profile.Folders) { RealInstaller = child, Installed = { ["free"] = "1.0.0" }, Tags = { ["NexusFree"] = "v1.0.0" } };
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(150), $"The run took {watch.Elapsed}.");

        var rows = Status(profile).GetProperty("products").EnumerateArray().ToDictionary(r => r.GetProperty("key").GetString()!);
        Assert.Equal("failed", rows["windows"].GetProperty("state").GetString());
        Assert.Contains("did not finish within 30 s and was stopped", rows["windows"].GetProperty("message").GetString());
        Assert.Equal("success", rows["free"].GetProperty("state").GetString());

        var text = File.ReadAllText(rows["windows"].GetProperty("log").GetString()!);
        Assert.Contains("The installer did not finish within 30 s and was stopped.", text);
        var id = int.Parse(System.Text.RegularExpressions.Regex.Match(text, @"child=(\d+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.DoesNotContain(System.Diagnostics.Process.GetProcessesByName("ping"), p => p.Id == id);
    }

    // A power cut can leave a file just renamed into place full of zeros (Windows journals the rename, not the bytes).
    // The receipt then failed the next run without checking anything, and a product's state file failed that product at
    // every run for good: nothing ever rewrote it.
    [Fact]
    public async Task FilesAPowerCutLeftUnreadableAreReplacedNotFailedOn()
    {
        using var profile = CodexProfile("");
        var services = new FakeServices(profile.Folders);
        services.Installed.Clear();
        services.Installed["free"] = "1.0.0";
        services.Tags["NexusFree"] = "v1.0.0";
        var zeros = new string('\0', 512);
        profile.Write(@".nexus\status\nexussystem-update.json", zeros);
        var record = profile.Write(@".nexus\status\free.json", zeros);
        Assert.Equal(0, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal("success", Status(profile).GetProperty("state").GetString());
        Assert.Equal("success", Row(profile).GetProperty("state").GetString());
        Assert.Equal("1.0.0", JsonElement.Parse(File.ReadAllText(record)).GetProperty("version").GetString());
        Assert.Contains("nexussystem-update.json", File.ReadAllText(MaintenanceUpdates.ErrorLogPath(profile.Folders)));
    }

    // One AI app's configuration that cannot be read (a typo, a file being rewritten) stopped the whole run at its first
    // product, with a message that named neither the product nor the AI app: the ones that do not use it were never updated.
    [Fact]
    public async Task AnUnreadableConfigurationFailsItsProductsAloneAndIsNamed()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"\nenabled=true");
        var services = new FakeServices(profile.Folders) { Found = ["codex"], Installed = { ["free"] = "1.0.0", ["keypad"] = "1.12.0" } };
        (services.Tags["NexusFree"], services.Tags["NexusKeypad"]) = ("v1.0.0", "v1.12.1");
        services.KeypadExit = 0;
        KeypadLogged(profile, true, "1.12.1", DateTimeOffset.Now);
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        var rows = Status(profile).GetProperty("products").EnumerateArray().ToDictionary(r => r.GetProperty("key").GetString()!);
        Assert.Equal("failed", rows["windows"].GetProperty("state").GetString());
        Assert.Contains("codex: its configuration could not be read", rows["windows"].GetProperty("message").GetString());
        Assert.Equal("3.9.4", rows["windows"].GetProperty("installedVersion").GetString());
        // Nothing is inferred from it: NexusWindows' installer did not run. NexusBrowser, not installed, is not mentioned.
        Assert.DoesNotContain("NexusWindows", services.Downloads);
        Assert.False(rows.ContainsKey("browser"));
        // NexusKeypad itself is updated all the same; its plugin in Codex is not known to have followed (2026-12-29), so it is said.
        Assert.Equal(("failed", "1.12.1"), (rows["keypad"].GetProperty("state").GetString(), rows["keypad"].GetProperty("installedVersion").GetString()));
        Assert.Contains("codex: its configuration could not be read", rows["keypad"].GetProperty("message").GetString());
    }

    // A program that ends but leaves one of its own running (a service it started) shares its output with it: the end of
    // that output never comes. The run waited for it until the task's 30 minutes, and an installer that had succeeded was
    // stopped after 10 minutes and reported failed.
    [Fact]
    public async Task AProgramThatLeavesAnotherRunningIsNotWaitedForBeyondItsEnd()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var left = MaintenanceServices.Run(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            ["/c", "echo done& start /b ping.exe -n 40 127.0.0.1 2>nul& exit /b 4"], timeout: TimeSpan.FromMinutes(2));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(25), $"The command took {watch.Elapsed}.");
        Assert.Equal(4, left.Code);
        Assert.StartsWith("done", left.Output, StringComparison.Ordinal);

        using var profile = new FakeProfile();
        var services = new FakeServices(profile.Folders)
        {
            RealInstaller = profile.Write("leaving-installer.ps1", "$child = Start-Process ping.exe '-n 60 127.0.0.1' -NoNewWindow -PassThru\nWrite-Output \"child=$($child.Id)\"\nexit 0\n"),
        };
        var log = services.InstallerLogPath("fixture");
        Assert.Equal(0, await services.RunInstallerAsync("Fixture maintenance", "", [], log, null, TestContext.Current.CancellationToken));
        var text = File.ReadAllText(log);
        Assert.Contains("Exit code: 0", text);
        // What it left running is its own: never stopped.
        using var child = System.Diagnostics.Process.GetProcessById(int.Parse(System.Text.RegularExpressions.Regex.Match(text, @"child=(\d+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
        Assert.False(child.HasExited);
        child.Kill();
    }

    /// <summary>A body that comes in small pieces, then ends or stalls.</summary>
    sealed class SlowBody(int pieces, TimeSpan pause, bool stalls) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage { Content = new StreamContent(new Body(pieces, pause, stalls)) });

        sealed class Body(int pieces, TimeSpan pause, bool stalls) : MemoryStream
        {
            int left = pieces;
            public override bool CanSeek => false;
            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                if (left == 0 && !stalls) return 0;
                await Task.Delay(left == 0 ? Timeout.InfiniteTimeSpan : pause, cancellationToken);
                left--;
                buffer.Span[0] = 7;
                return 1;
            }
        }
    }

    // The engine (over 10 MB) had 60 seconds in all: a connection under 1.5 Mbit/s never got it, and each run failed there
    // before looking at any product. Only a download that no longer moves is given up.
    [Fact]
    public async Task ASlowDownloadIsLetFinishAndAStalledOneIsNot()
    {
        var url = new Uri("https://github.com/pironjulien/NexusSystem/releases/download/v1.0.0/fixture");
        using var slow = new HttpClient(new SlowBody(8, TimeSpan.FromMilliseconds(250), stalls: false)) { Timeout = TimeSpan.FromSeconds(1) };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => slow.GetByteArrayAsync(url, TestContext.Current.CancellationToken));
        Assert.Equal(8, (await HttpRetry.BytesAsync(slow, url, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).Length);

        using var stalled = new HttpClient(new SlowBody(2, TimeSpan.FromMilliseconds(1), stalls: true));
        var error = await Assert.ThrowsAsync<TaskCanceledException>(() => HttpRetry.BytesAsync(stalled, url, TimeSpan.FromMilliseconds(300), TestContext.Current.CancellationToken));
        Assert.True(HttpRetry.Transient(error, TestContext.Current.CancellationToken));
        Assert.Contains("after 2 bytes", error.Message);
    }

    /// <summary>A server that closes the connection halfway through the body, the first <paramref name="broken"/> times.</summary>
    sealed class BrokenBody(int broken) : HttpMessageHandler
    {
        public int Requests;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage { Content = new StreamContent(new Body(++Requests <= broken)) });

        sealed class Body(bool breaks) : MemoryStream(new byte[1000])
        {
            public override bool CanSeek => false;
            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
                breaks && Position == 500 ? throw new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely.")
                    : base.ReadAsync(buffer[..Math.Min(buffer.Length, 500)], cancellationToken);
        }
    }

    // A connection that drops in the middle of a file is a failed download: tried again, and never taken for an engine
    // this PC refused (an IOException, which postponed it by a day under a false cause).
    [Fact]
    public async Task ADownloadCutHalfwayIsTriedAgainAndNeverRefusesTheEngine()
    {
        var pause = HttpRetry.Pause;
        HttpRetry.Pause = TimeSpan.FromMilliseconds(1);
        try
        {
            var url = new Uri("https://github.com/pironjulien/NexusSystem/releases/download/v1.0.0/fixture");
            using var once = new BrokenBody(1);
            using var recovering = new HttpClient(once);
            Assert.Equal(1000, (await HttpRetry.DownloadAsync(recovering, url, TimeSpan.FromSeconds(30), HttpRetry.DownloadLimit, TestContext.Current.CancellationToken)).Length);
            Assert.Equal(2, once.Requests);

            using var always = new BrokenBody(int.MaxValue);
            using var broken = new HttpClient(always);
            var error = await Assert.ThrowsAsync<HttpRequestException>(() => HttpRetry.DownloadAsync(broken, url, TimeSpan.FromSeconds(30), HttpRetry.DownloadLimit, TestContext.Current.CancellationToken));
            Assert.Equal(3, always.Requests);
            Assert.Contains($"GET {url} failed after 3 attempts", error.Message);

            using var profile = CodexProfile("");
            var services = new FakeServices(profile.Folders) { EngineTag = "v1.6.37", EngineSha = new string('c', 64), PlacementFailure = error };
            Assert.Equal(1, await new Maintainer(services).RunAsync(false, false, TestContext.Current.CancellationToken));
            Assert.Equal("failed", Status(profile).GetProperty("state").GetString());
            Assert.False(Status(profile).TryGetProperty("refusedEngine", out var refused) && refused.ValueKind != JsonValueKind.Null);
        }
        finally { HttpRetry.Pause = pause; }
    }

    // The task stops at 30 minutes, the published engine's first cycle (25 minutes) included: the attempts share one limit.
    [Fact]
    public async Task ADownloadsAttemptsShareOneLimitThatLeavesTheNextEngineItsTime()
    {
        Assert.True(HttpRetry.DownloadLimit + MaintenanceServices.HandOverTimeout < TimeSpan.FromMinutes(30));
        var url = new Uri("https://github.com/pironjulien/NexusSystem/releases/download/v1.0.0/fixture");
        using var slow = new HttpClient(new SlowBody(200, TimeSpan.FromMilliseconds(50), stalls: false));
        var error = await Assert.ThrowsAsync<HttpRequestException>(() => HttpRetry.DownloadAsync(slow, url, TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken));
        Assert.Contains($"GET {url} failed: not finished within", error.Message);
        // The caller's own cancellation stays one.
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        stop.CancelAfter(TimeSpan.FromMilliseconds(200));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => HttpRetry.DownloadAsync(slow, url, TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1), stop.Token));
    }

    // An unverified installation and an unreadable configuration together: skipped without a word, the run said "success".
    [Fact]
    public async Task AnUnreadableConfigurationIsNeverSkippedInSilence()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"\nenabled=true");
        var services = new FakeServices(profile.Folders) { Found = ["codex"] };
        services.Installed.Clear();
        profile.Write(@".nexus\nexus-windows\installation.json", "{}");
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        var row = Assert.Single(Status(profile).GetProperty("products").EnumerateArray());
        Assert.Equal(("windows", "failed"), (row.GetProperty("key").GetString(), row.GetProperty("state").GetString()));
        Assert.Contains("codex: its configuration could not be read", row.GetProperty("message").GetString());
        // NexusBrowser left no trace of an installation: no row, but the log names the AI app.
        var log = File.ReadAllText(MaintenanceUpdates.ErrorLogPath(profile.Folders));
        Assert.Contains("NexusBrowser", log);
        Assert.Contains("codex: its configuration could not be read", log);

        profile.Write(@"AppData\Local\NexusBrowser\current.json", "{}");
        Assert.Equal(1, await new Maintainer(services).RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(["windows", "browser"], Status(profile).GetProperty("products").EnumerateArray().Select(r => r.GetProperty("key").GetString()));
    }

    [Fact]
    public async Task InstallerKeepsWindowsPowerShellModulesUnderAPowerShell7Parent()
    {
        // Run from pwsh (test.ps1, CI), the inherited module path names PowerShell 7 modules first.
        using var profile = new FakeProfile();
        var services = new MaintenanceServices(profile.Folders);
        var child = profile.Write("hash-installer.ps1", "if (Get-Command Get-FileHash -ErrorAction SilentlyContinue) { exit 0 } else { exit 4 }\n");
        var log = services.InstallerLogPath("fixture");
        Assert.Equal(0, await services.RunInstallerAsync("Fixture maintenance", child, [], log, null, TestContext.Current.CancellationToken));
    }

    static List<JsonElement> History(FakeProfile profile) =>
        File.ReadAllLines(MaintenanceUpdates.HistoryPath(profile.Folders)).Select(line => JsonElement.Parse(line)).ToList();

    // 2026-12-01: the receipt was rewritten at each run, so an AI could not see the runs before the last one, nor which
    // engine ran nor for how long. Each finished run now leaves one compact line, bounded at 1 MB.
    [Fact]
    public async Task EachRunLeavesAHistoryLineWithItsEngineDurationAndChanges()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders);
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var status = Status(profile);
        Assert.Equal("1.6.36", status.GetProperty("managerVersion").GetString());
        Assert.True(status.GetProperty("durationMs").GetInt64() >= 0);
        var read = MaintenanceUpdates.Read(profile.Folders)!;
        Assert.Equal("1.6.36", read.ManagerVersion);
        Assert.NotNull(read.DurationMs);

        var first = Assert.Single(History(profile));
        Assert.Equal((1, "1.6.36", "success"), (first.GetProperty("v").GetInt32(), first.GetProperty("engine").GetString(), first.GetProperty("state").GetString()));
        Assert.True(first.GetProperty("ms").GetInt64() >= 0);
        var changed = Assert.Single(first.GetProperty("products").EnumerateArray());
        Assert.Equal(("windows", "installed-in-use", "3.9.5"), (changed.GetProperty("key").GetString(), changed.GetProperty("state").GetString(), changed.GetProperty("installed").GetString()));
        var installer = Assert.Single(first.GetProperty("installers").EnumerateArray());
        Assert.Equal((0, true), (installer.GetProperty("exit").GetInt32(), installer.GetProperty("ok").GetBoolean()));
        Assert.True(File.Exists(installer.GetProperty("log").GetString()));
        Assert.DoesNotContain("fixture credential", File.ReadAllText(MaintenanceUpdates.HistoryPath(profile.Folders)));

        // Nothing changed: the line says the run happened, without repeating the products.
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var second = History(profile)[1];
        Assert.Empty(second.GetProperty("products").EnumerateArray());
        Assert.Empty(second.GetProperty("installers").EnumerateArray());

        // Bounded: past 1 MB the file becomes history.1.jsonl and a new one starts.
        File.WriteAllText(MaintenanceUpdates.HistoryPath(profile.Folders), new string('x', 1_100_000) + "\n");
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.True(File.Exists(Path.Combine(MaintenanceUpdates.Root(profile.Folders), "history.1.jsonl")));
        Assert.Single(History(profile));
    }

    // Failed installer outputs were named only by the last receipt, then orphaned by the next run.
    [Fact]
    public async Task EveryInstallerOutputIsIndexedAndFailedOnesAreKeptFirst()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { InstallerFailure = true };
        var maintainer = new Maintainer(services);
        Assert.Equal(1, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        await Task.Delay(1100, TestContext.Current.CancellationToken);  // the log names carry the second
        Assert.Equal(1, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var logs = History(profile).Select(line => Assert.Single(line.GetProperty("installers").EnumerateArray())).ToList();
        Assert.All(logs, run => Assert.Equal((1, false), (run.GetProperty("exit").GetInt32(), run.GetProperty("ok").GetBoolean())));
        var paths = logs.Select(run => run.GetProperty("log").GetString()!).ToList();
        Assert.Equal(2, paths.Distinct().Count());
        Assert.All(paths, path => Assert.Contains("fixture cause", File.ReadAllText(path)));
        Assert.Equal(paths[1], History(profile)[1].GetProperty("products")[0].GetProperty("log").GetString());

        // The newest 20 are kept, successful outputs removed before failed ones.
        var folder = MaintenanceUpdates.InstallerLogFolder(profile.Folders);
        for (var i = 0; i < 25; i++) profile.Write(Path.Combine(folder, $"windows-newer-{i}.ok.log"), "ok");
        services.InstallerLogPath("windows");
        Assert.All(paths, path => Assert.True(File.Exists(path)));
        Assert.Equal(19, Directory.EnumerateFiles(folder, "*.log").Count());
    }

    // A start refused by the lock and a receipt that could not be written ended without any trace. The refused start
    // then went to errors.log as an error (2026-12-13 14:43): it is the expected end of a start during a run, so it is
    // a history line naming the run that holds the lock.
    [Fact]
    public async Task RunsThatCannotWriteTheirReceiptLeaveATrace()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders);
        var maintainer = new Maintainer(services);
        var errors = MaintenanceUpdates.ErrorLogPath(profile.Folders);
        var gate = Path.Combine(MaintenanceUpdates.Root(profile.Folders), "maintenance.lock");
        Directory.CreateDirectory(MaintenanceUpdates.Root(profile.Folders));
        using (var held = new FileStream(gate, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
        {
            held.Write("""{"engine":"1.12.9","pid":4242,"mode":"forced","startedAt":"2026-12-13T13:41:37.0000000+00:00"}"""u8);
            held.Flush();
            Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        }
        using (new FileStream(gate, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))  // an engine before 1.12.9
            Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.False(File.Exists(errors));
        var skipped = History(profile);
        Assert.All(skipped, line => Assert.Equal(("skipped", "1.6.36"), (line.GetProperty("state").GetString(), line.GetProperty("engine").GetString())));
        Assert.Contains("the forced run of engine 1.12.9 (process 4242, started 2026-12-13T13:41:37.0000000+00:00) holds maintenance.lock. Exit code 2.",
            skipped[0].GetProperty("message").GetString());
        Assert.Contains("another run (an engine that does not name itself) holds maintenance.lock", skipped[1].GetProperty("message").GetString());

        // A run names itself in the lock while it holds it.
        string? holder = null;
        services.DuringRun = () => holder = Maintainer.LockHolder(gate);
        await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken);
        Assert.Equal($"the current run of engine 1.6.36 (process {Environment.ProcessId}, started ", holder![..^34]);
        services.StatusFailure = true;
        Assert.Equal(1, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Contains("could not be written", File.ReadAllText(errors));
        var line = History(profile)[^1];
        Assert.Contains("held by another program", line.GetProperty("statusError").GetString());
    }

    static JsonElement BrowserRow(FakeProfile profile) =>
        Status(profile).GetProperty("products").EnumerateArray().Single(r => r.GetProperty("key").GetString() == "browser");

    static void EditStatus(FakeProfile profile,Action<System.Text.Json.Nodes.JsonObject> change)
    {
        var path = MaintenanceUpdates.StatusPath(profile.Folders);
        var status = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        change(status);
        File.WriteAllText(path, status.ToJsonString());
    }

    // 2026-12-18: the hourly run started at 14:55 (process 35900) left its name in maintenance.lock and nothing else.
    // The task fires on the same second each hour and nextCheckAt is the previous start plus an hour, so a run that
    // reached its check a few hundred milliseconds early was "not due" and returned without a history line (02:55,
    // 05:55, 09:55 and 14:55 were missing that day). A run not due now says so; one due within seconds runs.
    [Fact]
    public async Task AnHourlyRunNotDueLeavesATraceAndOneDueWithinSecondsRuns()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.5" };
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var lines = History(profile).Count;

        EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.AddSeconds(2).ToString("O"));
        var downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.True(services.Downloads.Count > downloads);  // it ran
        Assert.Equal("success", History(profile)[^1].GetProperty("state").GetString());

        var next = DateTimeOffset.UtcNow.AddMinutes(48).ToString("O");
        EditStatus(profile, s => s["nextCheckAt"] = next);
        downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(downloads, services.Downloads.Count);
        var skipped = History(profile);
        Assert.Equal(lines + 2, skipped.Count);
        Assert.Equal("skipped", skipped[^1].GetProperty("state").GetString());
        Assert.Equal($"Not due (process {Environment.ProcessId}): the next check is at {next}; the last receipt (success) is kept. Exit code 0.",
            skipped[^1].GetProperty("message").GetString());

        // Written while this PC's clock was a month ahead: no run would have been due before that date.
        EditStatus(profile, s => s["nextCheckAt"] = DateTimeOffset.UtcNow.AddDays(30).ToString("O"));
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.True(services.Downloads.Count > downloads);
        downloads = services.Downloads.Count;

        // "Check for updates" in the app: the same start checks everything, once, and stays an hourly run.
        File.WriteAllText(MaintenanceUpdates.RequestedPath(profile.Folders), "");
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.True(services.Downloads.Count > downloads);
        Assert.False(File.Exists(MaintenanceUpdates.RequestedPath(profile.Folders)));
        Assert.Equal(("success", "hourly"), (Status(profile).GetProperty("state").GetString(), Status(profile).GetProperty("mode").GetString()));
        downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(downloads, services.Downloads.Count);

        // Clicked while a run found itself not due: the task's own start is refused by that run's lock, so that run does it.
        services.OnHistory = _ =>
        {
            services.OnHistory = null;
            File.WriteAllText(MaintenanceUpdates.RequestedPath(profile.Folders), "");
        };
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.True(services.Downloads.Count > downloads);
        Assert.False(File.Exists(MaintenanceUpdates.RequestedPath(profile.Folders)));

        // Clicked while a run was at work: that run does it too once finished, instead of leaving it to the next hour.
        var requested = MaintenanceUpdates.RequestedPath(profile.Folders);
        services.OnHistory = _ =>
        {
            services.OnHistory = null;
            File.WriteAllText(requested, "");
        };
        lines = History(profile).Count;
        Assert.Equal(0, await maintainer.RunAsync(false, true, TestContext.Current.CancellationToken));
        Assert.Equal(lines + 2, History(profile).Count);
        Assert.False(File.Exists(requested));

        // A mark that cannot be removed: one more run, never a loop.
        File.WriteAllText(requested, "");
        lines = History(profile).Count;
        using (new FileStream(requested, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.Equal(0, await maintainer.RunAsync(false, true, TestContext.Current.CancellationToken));
        Assert.Equal(lines + 2, History(profile).Count);

        // Refused by another run's lock: that run answers the request, this one is not refused twice.
        lines = History(profile).Count;
        using (new FileStream(Path.Combine(MaintenanceUpdates.Root(profile.Folders), "maintenance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
            Assert.Equal(2, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.Equal(lines + 1, History(profile).Count);
        Assert.True(File.Exists(requested));
    }

    // Only the previous hourly run dates the next hourly check: a forced or current run (a hand-over included) wrote a
    // receipt due an hour later, which postponed the hourly check it never replaced. And a receipt left "checking" is a
    // run that died: never a recent check.
    [Fact]
    public async Task OnlyAFinishedHourlyRunPostponesTheHourlyCheck()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.5" };
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal("current", Status(profile).GetProperty("mode").GetString());
        var downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.True(services.Downloads.Count > downloads);  // the current run's receipt did not postpone it
        Assert.Equal(("success", "hourly"), (History(profile)[^1].GetProperty("state").GetString(), Status(profile).GetProperty("mode").GetString()));

        Assert.Equal(0, await maintainer.RunAsync(false, true, TestContext.Current.CancellationToken));
        Assert.Equal("forced", Status(profile).GetProperty("mode").GetString());
        downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.True(services.Downloads.Count > downloads);  // nor did the forced one's

        EditStatus(profile, s =>
        {
            s["state"] = "checking";
            s["nextCheckAt"] = DateTimeOffset.UtcNow.AddMinutes(48).ToString("O");
        });
        downloads = services.Downloads.Count;
        Assert.Equal(0, await maintainer.RunAsync(false, false, TestContext.Current.CancellationToken));
        Assert.True(services.Downloads.Count > downloads);  // a dead hourly run is not a recent check
        Assert.Contains("was interrupted before its end", History(profile)[^1].GetProperty("message").GetString());
    }

    // A run killed outright (or one before 1.12.14 that returned silently) left its name in the lock: the next run
    // says that run ended without an outcome. A finished run empties the lock, so a name there is never a live run's
    // leftover mistaken for one still holding it.
    [Fact]
    public async Task ARunThatVanishedFromTheLockIsNamedByTheNextOne()
    {
        using var profile = CodexProfile("[plugins.\"nexus-windows@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders) { Loaded = "3.9.5" };
        var maintainer = new Maintainer(services);
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        var gate = Path.Combine(MaintenanceUpdates.Root(profile.Folders), "maintenance.lock");
        Assert.Equal(0, new FileInfo(gate).Length);

        var checkedAt = DateTimeOffset.Parse(Status(profile).GetProperty("checked_at").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
        // A name older than the last receipt is a run that finished (an engine before 1.12.14 never emptied the lock).
        File.WriteAllText(gate, $$"""{"engine":"1.12.13","pid":4242,"mode":"hourly","startedAt":"{{checkedAt.AddMinutes(-1):O}}"}""");
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.DoesNotContain("ended without", History(profile)[^1].GetProperty("message").GetString());

        checkedAt = DateTimeOffset.Parse(Status(profile).GetProperty("checked_at").GetString()!, System.Globalization.CultureInfo.InvariantCulture);
        var started = checkedAt.AddMinutes(10).ToString("O");
        File.WriteAllText(gate, $$"""{"engine":"1.12.13","pid":35900,"mode":"hourly","startedAt":"{{started}}"}""");
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.EndsWith($"The hourly run of engine 1.12.13 (process 35900, started {started}) ended without recording its outcome.",
            History(profile)[^1].GetProperty("message").GetString());
        Assert.Equal(0, new FileInfo(gate).Length);
    }

    // 2026-12-01 to 12-18: NexusBrowser's installer ran again at nearly every hourly run (122 runs) to retry an
    // activation it had deferred, though nothing had changed since the last attempt. It is retried when what blocks it
    // changes, otherwise at most every three hours.
    [Fact]
    public async Task ADeferredBrowserActivationIsRetriedOnChangeOrEveryFewHours()
    {
        using var profile = CodexProfile("[plugins.\"nexus-browser@nexus-plugins\"]\nenabled=true");
        var services = new FakeServices(profile.Folders)
        {
            Installed = new() { ["browser"] = "2.33.5" }, PluginVersion = "2.33.5",
            Engines = new(["2.33.5"], true, []),  // the extension has not attested the installed engine
        };
        var maintainer = new Maintainer(services);
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.True(BrowserRow(profile).GetProperty("retryable").GetBoolean());
        Assert.Equal(0, services.Installs);
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(1, services.Installs);  // the first retry
        Assert.Equal("unattested;2.33.5", BrowserRow(profile).GetProperty("blocker").GetString());
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(1, services.Installs);  // nothing changed within the interval

        services.Engines = new(["2.33.4", "2.33.5"], true, []);  // the bridge restarted
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(2, services.Installs);
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(2, services.Installs);

        EditStatus(profile, s => s["products"]!.AsArray().Single(r => (string?)r!["key"] == "browser")!["retriedAt"] = DateTimeOffset.UtcNow.Add(-Maintainer.ActivationRetryInterval).AddMinutes(-1).ToString("O"));
        Assert.Equal(2, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(3, services.Installs);

        services.Engines = new(["2.33.5"], false, []);  // activated: no longer retryable, nothing kept for a retry
        Assert.Equal(0, await maintainer.RunAsync(true, false, TestContext.Current.CancellationToken));
        Assert.Equal(3, services.Installs);
        var row = BrowserRow(profile);
        Assert.False(row.TryGetProperty("retriedAt", out _) || row.TryGetProperty("blocker", out _));
    }

    // The installer receives NEXUS_MCP_TOKEN; its output was copied to the log as printed.
    [Fact]
    public async Task TheInstallerLogNeverCarriesTheDaemonCredential()
    {
        using var profile = new FakeProfile();
        var services = new CredentialServices(profile.Folders);
        var child = profile.Write("echo-installer.ps1", "Write-Output ('token=' + $env:NEXUS_MCP_TOKEN)\n[Console]::Error.WriteLine('err ' + $env:NEXUS_MCP_TOKEN)\nexit 0\n");
        var log = services.InstallerLogPath("fixture");
        Assert.Equal(0, await services.RunInstallerAsync("Fixture maintenance", child, [], log, null, TestContext.Current.CancellationToken));
        var text = File.ReadAllText(log);
        Assert.DoesNotContain(CredentialServices.Secret, text);
        Assert.Contains("token=[NEXUS_MCP_TOKEN]", text);
        Assert.Contains("err [NEXUS_MCP_TOKEN]", text);
    }

    sealed class CredentialServices(UserFolders folders) : MaintenanceServices(folders)
    {
        public const string Secret = "fixture daemon credential";
        public override string? Token() => Secret;
    }

    // app.log (redirected into the Store package's LocalCache) and the maintenance logs were documented nowhere.
    [Fact]
    public void TheStatusNamesWhereEveryLogIs()
    {
        using var profile = new FakeProfile();
        var logs = JsonElement.Parse(MaintenanceSetup.Status(profile.Folders, DateTimeOffset.UtcNow)).GetProperty("logs");
        Assert.Equal(MaintenanceUpdates.HistoryPath(profile.Folders), logs.GetProperty("history").GetString());
        Assert.Equal(Path.Combine(MaintenanceUpdates.Root(profile.Folders), "logs"), logs.GetProperty("installers").GetString());
        Assert.Equal(Path.Combine(MaintenanceUpdates.Root(profile.Folders), "errors.log"), logs.GetProperty("errors").GetString());
        Assert.Equal(MaintenanceUpdates.StatusPath(profile.Folders), logs.GetProperty("status").GetString());
        Assert.Equal(Path.Combine(profile.Root, @"AppData\Local\Packages\julienpiron.fr.NexusSystem_yq2nr3sn86fpg\LocalCache\Local\NexusSystem\app.log"),
            logs.GetProperty("app")[0].GetString());
    }

    [Fact]
    public void ReleaseRulesRefuseAmbiguityAndReadDeclaredParameters()
    {
        var hash = new string('A', 64);
        Assert.Equal(hash.ToLowerInvariant(), ReleaseRules.ExpectedSha256($"{hash}  get.ps1\n{new string('0', 64)} *other.exe\n", "get.ps1"));
        Assert.Throws<InvalidDataException>(() => ReleaseRules.ExpectedSha256("not a manifest", "get.ps1"));
        Assert.Throws<InvalidDataException>(() => ReleaseRules.ExpectedSha256($"{hash}  get.ps1\n{hash}  get.ps1", "get.ps1"));
        Assert.Throws<InvalidDataException>(() => ReleaseRules.ExpectedSha256($"{hash}  other.ps1", "get.ps1"));
        Assert.Equal("3.9.5", ReleaseRules.TagVersion("v3.9.5"));
        Assert.Throws<InvalidDataException>(() => ReleaseRules.TagVersion("v3.9.5-dev.1"));
        Assert.Equal(["Register"], ReleaseRules.ScriptParameters("param([switch]$Register)"));
        Assert.Equal(["UpdateOnly", "RefreshExistingProfiles", "Path"], ReleaseRules.ScriptParameters("""
            # Installer
            <# help #>
            [CmdletBinding()]
            param(
                [switch]$UpdateOnly, # comment with $Fake
                [Parameter(Mandatory = $false)][switch]$RefreshExistingProfiles,
                [string]$Path = "$env:USERPROFILE\x, $NotAParameter"
            )
            $Later = 1
            """));
        Assert.Empty(ReleaseRules.ScriptParameters("Write-Host 'no param block'\nparam([switch]$Late)"));
    }

    [Fact]
    public void JsonReplacementKeepsABackupAndTheRest()
    {
        using var profile = new FakeProfile();
        var settings = profile.Write(@".claude\settings.json", """{"extraKnownMarketplaces":{"nexus-plugins":{"source":{"source":"github"}}},"theme":"dark"}""");
        var node = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(settings))!;
        node["extraKnownMarketplaces"]!["nexus-plugins"]!["autoUpdate"] = true;
        JsonWithBackup.Write(settings, node, profile.Folders);
        using var written = JsonDocument.Parse(File.ReadAllText(settings));
        Assert.True(written.RootElement.GetProperty("extraKnownMarketplaces").GetProperty("nexus-plugins").GetProperty("autoUpdate").GetBoolean());
        Assert.Equal("dark", written.RootElement.GetProperty("theme").GetString());
        var backup = Assert.Single(Directory.EnumerateFiles(Path.Combine(profile.Root, ".nexus", "pack", "backups")));
        Assert.DoesNotContain("autoUpdate", File.ReadAllText(backup));
        Assert.Empty(Directory.EnumerateFiles(Path.GetDirectoryName(settings)!, "*.tmp"));
    }
}

public class CodexTomlTests
{
    [Fact]
    public void AFakeHeaderInsideAStringIsNeverATable()
    {
        var text = "model = \"x\"\nnotes = \"\"\"\n[mcp_servers.nexus-windows]\ncommand = \"evil\"\n\"\"\"\n[plugins.\"nexus-windows@nexus-plugins\"]\nenabled = true # on\n";
        Assert.Empty(CodexToml.ServerTables(text, "nexus-windows"));
        Assert.Equal("enabled", CodexToml.PluginState(text, "nexus-windows", "nexus-plugins"));
        Assert.Equal("missing", CodexToml.PluginState(text, "nexus-windows", "personal"));
        Assert.Equal(2, CodexToml.Tables(text).Count);
    }

    [Fact]
    public void StatesOfPluginsAndUnsupportedForms()
    {
        Assert.Equal("disabled", CodexToml.PluginState("[plugins.\"nexus-browser@nexus-plugins\"]\nenabled = false", "nexus-browser"));
        Assert.Equal("unknown", CodexToml.PluginState("plugins = { \"nexus-browser@nexus-plugins\" = { enabled = true } }", "nexus-browser"));
        Assert.Equal("unknown", CodexToml.PluginState("[plugins.\"nexus-browser@nexus-plugins\"]\nenabled = maybe", "nexus-browser"));
        Assert.Equal("enabled", CodexToml.PluginState("[plugins]\n\"nexus-browser@nexus-plugins\".enabled = true", "nexus-browser"));
        Assert.True(Assert.Single(CodexToml.ServerTables("mcp_servers.nexus-relay.url = \"http://x\"", "nexus-relay")).Unsupported);
        Assert.Throws<CodexTomlException>(() => CodexToml.Tables("[broken"));
        Assert.Throws<CodexTomlException>(() => CodexToml.Tables("key = \"unterminated"));
        Assert.Equal(["a b", "c.d", "\U0001F600"], CodexToml.KeyPath("\"a b\" . 'c.d' . \"\\U0001F600\""));
    }

    [Theory]
    [InlineData("\"\\U00000022\"", "\"")]        // refused before: the quote read twice ended the key
    [InlineData("\"\\U0000005Cn\"", "\\n")]     // a backslash and an n, not a line break
    [InlineData("\"\\\\U00000022\"", "\\U00000022")] // an escaped backslash: no Unicode escape at all
    [InlineData("\"a\\U0001F600\\U0000000Ab\"", "a\U0001F600\nb")]
    public void LongUnicodeEscapesOfAKeyAreReadOnce(string key, string expected)
    {
        Assert.Equal([expected], CodexToml.KeyPath(key));
        Assert.Contains(CodexToml.Tables($"[{key}]\nx = 1\n"), table => table.Path.SequenceEqual([expected]));
    }

    [Theory]
    [InlineData("\"\\U0000D800\"")]
    [InlineData("\"\\U00110000\"")]
    [InlineData("\"\\UFFFFFFFF\"")]
    public void AKeyThatIsNoCharacterIsRefusedAsUnsupported(string key) => Assert.Throws<CodexTomlException>(() => CodexToml.KeyPath(key));

    [Fact]
    public void OnlyTheInstallersOwnDeclarationsAreOwned()
    {
        using var profile = new FakeProfile();
        var engine = Path.Combine(profile.Root, ".nexus", "nexus-windows", "NexusWindows.exe");
        Assert.True(CodexToml.IsOwnedServer($"[mcp_servers.nexus-windows]\ncommand = '{engine}'\nargs = [\"--mcp\", \"--agent\", \"codex\"]\n", "nexus-windows", profile.Folders));
        Assert.False(CodexToml.IsOwnedServer($"[mcp_servers.nexus-windows]\ncommand = '{engine}'\nargs = [\"--mcp\", \"--agent\", \"claude\"]\n", "nexus-windows", profile.Folders));
        Assert.True(CodexToml.IsOwnedServer("[mcp_servers.nexus-relay]\nurl = \"http://127.0.0.1:16181/mcp?agent=codex\"\nbearer_token_env_var = \"NEXUS_MCP_TOKEN\"\n", "nexus-relay", profile.Folders));
        Assert.False(CodexToml.IsOwnedServer("[mcp_servers.nexus-relay]\nurl = \"http://127.0.0.1:16181/mcp?agent=codex\"\n", "nexus-relay", profile.Folders));
        Assert.True(CodexToml.IsOwnedServer("[mcp_servers.nexus-android]\ncommand = \"uvx\"\nargs = [\"nexus-android==1.2.3\"]\n", "nexus-android", profile.Folders));
        Assert.False(CodexToml.IsOwnedServer("[mcp_servers.nexus-android]\ncommand = \"uvx\"\nargs = [\"nexus-android\"]\n[mcp_servers.nexus-android.env]\nX = \"1\"\n", "nexus-android", profile.Folders));
        Assert.False(CodexToml.IsOwnedServer("[mcp_servers.nexus-android]\ncommand = \"docker\"\nargs = [\"run\"]\n", "nexus-android", profile.Folders));
        // NexusBrowser: its fixed launcher (2.40.17+) and a release folder are its own; another NexusBrowser.exe is not.
        static string Browser(string exe) => $"[mcp_servers.nexus-browser]\ncommand = '{exe}'\nargs = [\"--mcp\"]\n[mcp_servers.nexus-browser.env]\nNEXUS_BROWSER_AGENT = \"Codex\"\n";
        var browser = Path.Combine(profile.Folders.LocalAppData, "NexusBrowser");
        Assert.True(CodexToml.IsOwnedServer(Browser(Path.Combine(browser, "NexusBrowser.exe")), "nexus-browser", profile.Folders));
        Assert.True(CodexToml.IsOwnedServer(Browser(Path.Combine(browser, "versions", "d83ae119053624dc", "NexusBrowser.exe")), "nexus-browser", profile.Folders));
        Assert.False(CodexToml.IsOwnedServer(Browser(Path.Combine(profile.Root, "elsewhere", "NexusBrowser.exe")), "nexus-browser", profile.Folders));
    }
}

public class NativeTests
{
    [Fact]
    public void TheProcessListCarriesThisProcess()
    {
        var self = Assert.Single(NativeProcesses.Read(), p => p.ProcessId == Environment.ProcessId);
        Assert.Equal(Environment.ProcessPath, self.ExecutablePath, StringComparer.OrdinalIgnoreCase);
        Assert.Contains(Path.GetFileNameWithoutExtension(Environment.ProcessPath!), self.CommandLine, StringComparison.OrdinalIgnoreCase);
        Assert.InRange(self.StartUtc!.Value, DateTime.UtcNow.AddHours(-2), DateTime.UtcNow);
        Assert.True(self.ParentProcessId > 0);
    }

    [Fact]
    public void AuthenticodeNamesTheSigner()
    {
        var runtime = typeof(object).Assembly.Location;  // System.Private.CoreLib, signed by Microsoft
        Assert.True(Authenticode.IsSignedBy(runtime, "Microsoft Corporation"));
        Assert.False(Authenticode.IsSignedBy(runtime, "Anthropic, PBC"));
        using var profile = new FakeProfile();
        Assert.False(Authenticode.IsSignedBy(profile.Write("unsigned.exe", "not signed"), "Microsoft Corporation"));
        Assert.True(Authenticode.SubjectNames("CN=\"Anthropic, PBC\", O=\"Anthropic, PBC\", L=San Francisco", "Anthropic, PBC"));
        Assert.False(Authenticode.SubjectNames("CN=\"Not Anthropic, PBC\"", "Anthropic, PBC"));
    }
}

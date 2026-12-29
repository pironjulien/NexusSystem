namespace NexusSystem.Tests;

public class RepositoryTests
{
    // The app shows a built-in product's description from Text.cs ("<Key>.About"); a missing key showed the raw key
    // ("Free.About" on the home tile, app 1.0.30.0). Every product of Products.cs needs its French and English text.
    [Fact]
    public void EveryBuiltInProductHasItsDescription()
    {
        var products = File.ReadAllText(Path.Combine(Repository.Root, "app", "src", "Nexus.Core", "Products.cs"));
        var text = File.ReadAllText(Path.Combine(Repository.Root, "app", "src", "Nexus.App", "Text.cs"));
        var keys = System.Text.RegularExpressions.Regex.Matches(products, @"public static readonly Product \w+ = new\(""(?<key>[a-z]+)""")
            .Select(m => m.Groups["key"].Value).ToList();
        Assert.NotEmpty(keys);
        foreach (var key in keys)
        {
            var about = char.ToUpperInvariant(key[0]) + key[1..] + ".About";
            Assert.Matches(@"\[""" + System.Text.RegularExpressions.Regex.Escape(about) + @"""\] = \(""[^""]+"",\s*""[^""]+""\)", text);
        }
    }

    // "1 n'ont pas abouti", "1 actions": a count that starts the sentence is wrong when it is 1; it comes after a colon.
    [Theory]
    [InlineData("ActivitySummary")]
    [InlineData("ActivityFailed")]
    public void ActivityCountsReadRightWithOne(string key)
    {
        var text = File.ReadAllText(Path.Combine(Repository.Root, "app", "src", "Nexus.App", "Text.cs"));
        Assert.Matches(@"\[""" + key + @"""\] = \(""[^""{]+ : \{0\}[^""]*"",\s*""[^""{]+: \{0\}[^""]*""\)", text);
    }

    // The Store's pictures showed NexusBrowser "not installed", or this PC's own bridge.
    [Fact]
    public void PicturesNeverReadThisPcsBrowserBridge()
    {
        var reads = Directory.GetFiles(Path.Combine(Repository.Root, "app", "src", "Nexus.App", "Pages"), "*.cs")
            .SelectMany(File.ReadAllLines).Where(line => line.Contains("BrowserBridge.StateAsync(", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(reads);
        Assert.All(reads, line => Assert.Contains("App.TakesPictures ? BridgeState.Connected :", line));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void FrontMatterPreservesFoldedDescription(string newline)
    {
        var path = Path.GetTempFileName();
        try
        {
            var skill = """
                ---
                name: folded-skill
                description: >-
                  Create layouts: preserve "quoted" text # literally.
                  Keep the same instructions.
                metadata:
                  short-description: A nested field is not a top-level field.
                ---
                # Skill

                """;
            File.WriteAllText(path, skill.ReplaceLineEndings(newline));
            var fields = Repository.FrontMatterOf(path);
            Assert.Equal("folded-skill", fields["name"]);
            Assert.Equal("Create layouts: preserve \"quoted\" text # literally. Keep the same instructions.", fields["description"]);
            Assert.False(fields.ContainsKey("short-description"));
        }
        finally { File.Delete(path); }
    }

    /// <summary>
    /// Antigravity is reached only through the interfaces it gives (its agentapi, its Conversation API), never through
    /// a debugging port: NexusRelay stopped in 1.19.1, and the app's hand-off copies the request instead (2026-12-16).
    /// </summary>
    [Fact]
    public void NoCodeReachesAntigravityThroughADebuggingPort()
    {
        string[] forbidden = ["DevToolsActivePort", "remote-debugging-port", "webSocketDebuggerUrl", "/json/list"];
        var offenders = Repository.TrackedFiles()
            .Where(f => f.StartsWith("app/src/", StringComparison.Ordinal) && f.EndsWith(".cs", StringComparison.Ordinal))
            .SelectMany(f => forbidden.Where(Repository.Text(f).Contains).Select(word => $"{f}: {word}"))
            .ToList();
        Assert.Empty(offenders);
    }

    /// <summary>
    /// `codex plugin list` downloads Codex's whole remote catalogue (240 MB) when its three-hour copy is stale: two
    /// minutes of a maintenance run on 2026-12-22, for a version the plugin's own files give.
    /// </summary>
    [Fact]
    public void MaintenanceNeverAsksCodexForItsPluginList()
    {
        var maintenance = Repository.Text("app/src/Nexus.Core/PluginMaintenance.cs");
        Assert.Contains("[\"plugin\", \"add\", id, \"--json\"]", maintenance);  // the commands are still written this way
        Assert.DoesNotContain("[\"plugin\", \"list\"", maintenance);
    }

    [Theory]
    [InlineData("description: Unquoted : colon")]
    [InlineData("description: \"never closed")]
    [InlineData("description: one\ndescription: two")]
    [InlineData("description: [never, closed")]
    [InlineData("description: one\n  name: badly indented")]
    public void FrontMatterRejectsMalformedYaml(string field)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, $"---\nname: invalid-skill\n{field}\n---\n");
            Assert.ThrowsAny<Exception>(() => Repository.FrontMatterOf(path));
        }
        finally { File.Delete(path); }
    }
}

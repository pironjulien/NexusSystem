using YamlDotNet.Core;

namespace NexusSystem.Tests;

public class RepositoryTests
{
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

    [Fact]
    public void FrontMatterRejectsMalformedYaml()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "---\nname: invalid-skill\ndescription: Unquoted : colon\n---\n");
            Assert.ThrowsAny<YamlException>(() => Repository.FrontMatterOf(path));
        }
        finally { File.Delete(path); }
    }
}

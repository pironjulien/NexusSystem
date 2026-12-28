using System.Text.Json;

namespace Nexus.Core;

/// <summary>
/// This PC's own choices for NexusSystem, outside the code and outside the app's virtualized AppData:
/// %USERPROFILE%\.nexus\nexussystem.json, for example {"skip": ["claude-desktop"]}. "skip" takes the names of
/// get-nexus.ps1's -Skip (products: windows, android, browser, relay, keypad; AI apps: claude-code,
/// claude-desktop, codex, antigravity). The app never offers what is skipped there, and get-nexus.ps1 adds them to its
/// -Skip. A missing or unreadable file means no choice.
/// </summary>
public sealed record LocalSettings(IReadOnlyList<string> Skip)
{
    public static readonly LocalSettings None = new([]);

    public static string FilePath(UserFolders folders) => Path.Combine(folders.Nexus, "nexussystem.json");

    public bool Skips(string name) => Skip.Contains(name, StringComparer.OrdinalIgnoreCase);

    public static LocalSettings Read(UserFolders folders)
    {
        try
        {
            var file = FilePath(folders);
            if (!File.Exists(file)) return None;
            return new(SkipNames(JsonFiles.Read(file)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return None;
        }
    }

    /// <summary>The names under "skip", a list or a single one ({"skip": "browser"}), as the pack, the maintenance and the app all read them.</summary>
    public static IReadOnlyList<string> SkipNames(JsonElement? settings)
    {
        if (settings?.Item("skip") is not { } skip) return [];
        var items = skip.ValueKind == JsonValueKind.Array ? skip.EnumerateArray().ToList() : [skip];
        return items.Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!.Trim().ToLowerInvariant())
            .Where(s => s.Length > 0).Distinct().ToList();
    }

    /// <summary>"autoUpdate": false. An unreadable file throws: the maintenance changes nothing then.</summary>
    public static bool AutoUpdateDisabled(UserFolders folders)
    {
        if (JsonFiles.Read(FilePath(folders)) is not { ValueKind: JsonValueKind.Object } choices) return false;
        return choices.EnumerateObject().Any(p => p.Name.Equals("autoUpdate", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.False);
    }
}

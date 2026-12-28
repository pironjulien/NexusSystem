using System.Runtime.InteropServices;
using System.Text.Json;

namespace Nexus.Core;

/// <summary>
/// A product's Claude Desktop extension (.mcpb), attached to each of its releases. The app downloads it into
/// ~\.nexus\claude-desktop (outside AppData: a real file, even from the Store package) and the user drops it on Claude
/// Desktop, which shows its own confirmation. Claude Desktop declares no .mcpb file association: opening the file would
/// only ask Windows which app to use.
/// </summary>
public sealed record DesktopExtension(Product Product, string Repo, string Name)
{
    public static DesktopExtension? For(Product product) => product.Key switch
    {
        // The single NexusWindows repository attaches the Claude profile's extension as nexus-windows-claude.mcpb.
        "windows" => new(product, "NexusWindows", "nexus-windows-claude"),
        "android" => new(product, "NexusAndroid", "nexus-android"),
        "browser" => new(product, "NexusBrowser", "nexus-browser"),
        _ => null,
    };

    public static string Folder(UserFolders folders) => Path.Combine(folders.Nexus, "claude-desktop");

    /// <summary>
    /// Offered when Claude Desktop is on this PC, unless this PC's settings skip Claude Desktop or the product
    /// (%USERPROFILE%\.nexus\nexussystem.json, LocalSettings).
    /// </summary>
    public bool Offered(UserFolders folders, LocalSettings settings) =>
        !settings.Skips("claude-desktop") && !settings.Skips(Product.Key) && AiApps.DesktopConfigFolders(folders).Count > 0;

    public string File(UserFolders folders) => Path.Combine(Folder(folders), Name + ".mcpb");

    /// <summary>
    /// The file its release publishes for this Windows. NexusBrowser names both architectures, the others only ARM64;
    /// the extension's own name (its manifest) is the same everywhere.
    /// </summary>
    public string Asset(bool arm64) => Name + (Product.Key == "browser" ? arm64 ? "-win-arm64" : "-win-x64" : arm64 ? "-arm64" : "") + ".mcpb";

    /// <summary>Installed in Claude Desktop: a folder of its "Claude Extensions" whose manifest.json has this name.</summary>
    public bool IsInstalled(UserFolders folders) => AiApps.DesktopConfigFolders(folders).Any(config =>
    {
        var root = Path.Combine(config, "Claude Extensions");
        return Directory.Exists(root) && Directory.EnumerateDirectories(root).Any(d => ManifestName(Path.Combine(d, "manifest.json")) == Name);
    });

    /// <summary>
    /// The latest release's extension, saved under ~\.nexus\claude-desktop; returns its path. Checked as every other
    /// Nexus download (checksum and build provenance): refused or unreachable, the file already there is kept.
    /// </summary>
    public async Task<string> DownloadAsync(MaintenanceServices services, CancellationToken cancel = default)
    {
        var file = File(services.Folders);
        Directory.CreateDirectory(Folder(services.Folders));
        var temporary = $"{file}.{Environment.ProcessId}.tmp";
        try
        {
            await services.PublishedAssetAsync(Repo, Asset(RuntimeInformation.OSArchitecture == Architecture.Arm64), temporary, cancel).ConfigureAwait(false);
            MaintenanceServices.Replace(temporary, file);
        }
        finally
        {
            System.IO.File.Delete(temporary);
        }
        return file;
    }

    static string? ManifestName(string path)
    {
        try
        {
            if (!System.IO.File.Exists(path)) return null;
            using var document = JsonDocument.Parse(System.IO.File.ReadAllText(path));
            return document.RootElement.TryGetProperty("name", out var name) ? name.GetString() : null;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

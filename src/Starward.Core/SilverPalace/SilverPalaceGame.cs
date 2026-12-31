namespace Starward.Core.SilverPalace;

/// <summary>
/// 《白银之城》（Silver Palace，国服 Elementa / 乐元素）安装布局常量。
/// 游戏本体位于安装根目录的 SilverPalace\Binaries\Win64\SilverPalaceClient-Win64-Shipping.exe。
/// </summary>
public static class SilverPalaceGame
{
    public const string StagingDirectory = ".starward-silver-palace";

    public const string IncompleteMarker = "incomplete";

    public const string RuntimeVersionPath = "SilverPalace/Saved/Version/Version.txt";


    public static bool IsInstallationIncomplete(string folder) =>
        File.Exists(Path.Combine(folder, StagingDirectory, IncompleteMarker));


    /// <summary>
    /// 读取游戏基础包版本（SilverPalace\Content\Paks\version.txt，格式为 "version:1.0.0.0"）。
    /// </summary>
    public static async Task<Version?> ReadInstalledVersionAsync(string folder, CancellationToken cancellation)
    {
        string path = Path.Combine(folder, "SilverPalace", "Content", "Paks", "version.txt");
        if (!File.Exists(path))
        {
            return null;
        }
        string version = await File.ReadAllTextAsync(path, cancellation).ConfigureAwait(false);
        const string prefix = "version:";
        if (version.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            version = version[prefix.Length..];
        }
        return Version.TryParse(version.Trim(), out Version? result) ? result : null;
    }
}

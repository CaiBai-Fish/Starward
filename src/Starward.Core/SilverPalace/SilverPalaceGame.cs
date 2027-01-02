namespace Starward.Core.SilverPalace;

/// <summary>
/// 《白银之城》（Silver Palace，Elementa / 乐元素）渠道配置。
/// </summary>
public sealed record SilverPalaceServer(
    string GameBiz,
    string LaunchServerBaseUrl,
    string LauncherVersion,
    string Language,
    string DisplayName,
    string LaunchEnvironment,
    string ExecutableName,
    string InstallationDirectory,
    bool IsGlobal);


/// <summary>
/// 游戏本体位于安装根目录的 SilverPalace\Binaries\Win64\SilverPalaceClient-Win64-Shipping.exe。
/// </summary>
public static class SilverPalaceGame
{
    public const string ChinaGameBiz = "silverpalace_cn";

    public const string GlobalGameBiz = "silverpalace_global";

    public const string ExecutableName = "SilverPalaceClient-Win64-Shipping.exe";

    public const string InstallationDirectory = "Silver Palace";

    public const string StagingDirectory = ".starward-silver-palace";

    public const string IncompleteMarker = "incomplete";

    public const string RuntimeVersionPath = "SilverPalace/Saved/Version/Version.txt";

    public static SilverPalaceServer China { get; } = new(
        ChinaGameBiz,
        "https://launch-server-ob.leyuansu.com",
        "1.2.8.2351",
        "zh_CN",
        "白银之城",
        "official_cn_release",
        ExecutableName,
        InstallationDirectory,
        false);

    /// <summary>
    /// 国际服（Elementa Global）启动器接口与环境常量。环境名来自官方国际服启动器：
    /// official_global_release。
    /// </summary>
    public static SilverPalaceServer Global { get; } = new(
        GlobalGameBiz,
        "https://launch-server-ob.silverpalacegame.com",
        "1.2.8.2345",
        "en_US",
        "Silver Palace (Global)",
        "official_global_release",
        ExecutableName,
        InstallationDirectory,
        true);


    public static bool IsSilverPalace(string gameBiz) => gameBiz is ChinaGameBiz or GlobalGameBiz;


    public static SilverPalaceServer GetServer(string gameBiz) => gameBiz switch
    {
        ChinaGameBiz => China,
        GlobalGameBiz => Global,
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Silver Palace server."),
    };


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

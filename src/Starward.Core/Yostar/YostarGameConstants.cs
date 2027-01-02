namespace Starward.Core.Yostar;

/// <summary>
/// Yostar 渠道下的单个游戏条目（内置清单）。
/// </summary>
public sealed record YostarGameProfile(
    string GameBiz,
    string GameTag,
    string DisplayName,
    string ExeName,
    string ApiBaseUrl,
    string LauncherVersion,
    string AuthSalt,
    string RootDirectoryName,
    string GameDirectoryName,
    string LaunchArgument);


/// <summary>
/// Yostar 渠道与内置游戏清单。
/// 明日方舟国际服（EN）与蓝色星原日服分别使用不同游戏标识和 API 域名，
/// 但共用同一套桌面启动器匿名签名协议。
/// </summary>
public static class YostarGameConstants
{
    public const string ApiBaseUrl = "https://api-launcher-en.yo-star.com";

    public const string JapanApiBaseUrl = "https://api-launcher-jp.yo-star.com";

    /// <summary>明日方舟国际服启动器标识，参与请求签名。</summary>
    public const string GameTag = "Arknights_EN";

    /// <summary>签名头中声明的启动器版本。</summary>
    public const string LauncherVersion = "1.8.1";

    /// <summary>签名盐值。</summary>
    public const string AuthSalt = "DE7108E9B2842FD460F4777702727869";

    public const string RootDirectoryName = "YostarGames";

    public const string GameDirectoryName = "Arknights_EN";

    public const string StartExeName = "Arknights";

    public const string ManifestFileName = "manifest.json";

    public const string ConfigFileName = "game-launcher-config.json";


    public static YostarGameProfile ArknightsEN { get; } = new(
        "arknights_global",
        GameTag,
        "Arknights (EN)",
        StartExeName,
        ApiBaseUrl,
        LauncherVersion,
        AuthSalt,
        RootDirectoryName,
        GameDirectoryName,
        "");

    /// <summary>
    /// 蓝色星原日服（Yostar AZUPRO_JP）。清单中的哈希为 CRC-64/XZ 十进制字符串。
    /// </summary>
    public static YostarGameProfile AzurPromiliaJP { get; } = new(
        "azurpromilia_jp",
        "AZUPRO_JP",
        "Azur Promilia (JP)",
        "AzurPromiliaJP",
        JapanApiBaseUrl,
        LauncherVersion,
        AuthSalt,
        RootDirectoryName,
        "AZUPRO_JP",
        "-start=azurpromilia_launcher");


    public static IReadOnlyList<YostarGameProfile> GameProfiles { get; } =
    [
        ArknightsEN,
        AzurPromiliaJP,
    ];


    public static bool IsYostarGame(string gameBiz) => gameBiz is "arknights_global" or "azurpromilia_jp";


    public static YostarGameProfile GetProfile(string gameBiz) => gameBiz switch
    {
        "arknights_global" => ArknightsEN,
        "azurpromilia_jp" => AzurPromiliaJP,
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Yostar game."),
    };
}

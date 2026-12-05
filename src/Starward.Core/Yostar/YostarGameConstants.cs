namespace Starward.Core.Yostar;

/// <summary>
/// Yostar 渠道下的单个游戏条目（占位实现，内置清单）。
/// </summary>
public sealed record YostarGameProfile(
    string GameBiz,
    string GameTag,
    string DisplayName,
    string ExeName);


/// <summary>
/// 明日方舟国际服（Yostar）渠道常量（占位）。
/// 说明：明日方舟国际服由 Yostar 发行，使用独立接口，与鹰角 gryphline 不同。
/// </summary>
public static class YostarGameConstants
{
    public const string ApiBaseUrl = "https://api-launcher-en.yo-star.com";

    /// <summary>启动器标识，参与请求签名。</summary>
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
        "Arknights");


    public static IReadOnlyList<YostarGameProfile> GameProfiles { get; } =
    [
        ArknightsEN,
    ];
}

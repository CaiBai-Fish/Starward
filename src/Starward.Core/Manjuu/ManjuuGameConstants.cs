namespace Starward.Core.Manjuu;

/// <summary>
/// 蛮啾渠道下的单个游戏条目（内置清单）。
/// </summary>
public sealed record ManjuuGameProfile(
    string GameBiz,
    string LauncherId,
    string AppId,
    string ChannelCode,
    string SubChannelCode,
    string SecretKey,
    string ApiBaseUrl,
    string ApiBackupBaseUrl,
    string CdnBaseUrl,
    string CdnBackupBaseUrl,
    string LauncherVersion,
    string Language,
    string GameId,
    string GameFolderName,
    string ExeName,
    string DisplayName);


/// <summary>
/// 蛮啾渠道与内置游戏清单。
/// 蓝色星原国服由蛮啾运营，国际服由不同发行商分地区运营：
/// JIMI 负责台港澳/国际版（使用同一套 Manjuu/JIMI 启动器接口），Yostar 负责日服，
/// Nexon 负责韩服。这里保留国服与 JIMI 渠道，日服走 Yostar 接口，韩服仅做本地识别。
/// </summary>
public static class ManjuuGameConstants
{
    public const string ApiBaseUrl = "https://api-grp.manjuu.com";

    public const string ApiBackupBaseUrl = "https://api-grp-l2.manjuu.com";

    /// <summary>文件 CDN 主域名。</summary>
    public const string CdnBaseUrl = "https://syncstation.manjuu.com/";

    /// <summary>文件 CDN 备用域名。</summary>
    public const string CdnBackupBaseUrl = "https://l2-syncstation.manjuu.com/";

    /// <summary>版本索引解密密钥（AES-192-CBC，24 字节 ASCII），JIMI 渠道同样使用该组密钥。</summary>
    public const string IndexAesKey = "mJ9dH2bR7fT1zW4eQ6cY8a==";

    /// <summary>版本索引解密 IV（16 字节 ASCII），JIMI 渠道同样使用该组密钥。</summary>
    public const string IndexAesIV = "aP3sD8fG0hJ6kL9z";

    /// <summary>国服游戏 ID，注册表键与接口参数使用。</summary>
    public const string GameId = "35";

    public const string GameFolderName = "AzurPromilia_Game";

    public const string ExeName = "AzurPromilia.exe";

    /// <summary>国服官服启动器 launcherId（C000）。</summary>
    public const string ChinaLauncherId = "93cdd43e096046138053253dc56d3562";

    /// <summary>启动器 appId（与游戏内 SDK 的 353 不同）。</summary>
    public const string LauncherAppId = "354";

    public const string ChannelCode = "C000";

    public const string SubChannelCode = "SC000";

    /// <summary>国服接口签名密钥，来自官方启动器配置。</summary>
    public const string SecretKey = "20bccb31-fb57-4683-b6d8-6314d43811f2";

    /// <summary>请求头中展示用的启动器版本号。</summary>
    public const string LauncherVersion = "1.0.1.1";

    /// <summary>
    /// 游戏启动参数，缺少时游戏提示“请使用启动器启动游戏”。
    /// </summary>
    public const string LaunchArgument = "-start=azurpromilia_launcher";


    public static ManjuuGameProfile ChinaAzurPromilia { get; } = new(
        "azurpromilia_cn",
        ChinaLauncherId,
        LauncherAppId,
        ChannelCode,
        SubChannelCode,
        SecretKey,
        ApiBaseUrl,
        ApiBackupBaseUrl,
        CdnBaseUrl,
        CdnBackupBaseUrl,
        LauncherVersion,
        "zh-Hans",
        GameId,
        GameFolderName,
        ExeName,
        "蓝色星原：旅谣");

    /// <summary>
    /// 蓝色星原台港澳/国际版（JIMI，appId 434 / C500）。渠道参数来自官方台服启动器安装包。
    /// </summary>
    public static ManjuuGameProfile GlobalAzurPromilia { get; } = new(
        "azurpromilia_global",
        "1a3ee4447516436a9ec4b5d1ec1635e2",
        "434",
        "C500",
        "SC000",
        "13236ff1-87c6-4331-9175-7b7bcaba7942",
        "https://api-grp-rgn1.jimi-global.com",
        "https://l2-api-grp-rgn1.jimi-global.com",
        "https://syncstation-rgn1.jimi-global.com/",
        "https://l2-syncstation-rgn1.jimi-global.com/",
        "1.0.2.2",
        "zht",
        "43",
        "AzurPromilia_TC_game",
        "AzurPromilia.exe",
        "Azur Promilia (Global)");


    public static IReadOnlyList<ManjuuGameProfile> GameProfiles { get; } =
    [
        ChinaAzurPromilia,
        GlobalAzurPromilia,
    ];


    public static bool IsManjuuGame(string gameBiz) => gameBiz is "azurpromilia_cn" or "azurpromilia_global";


    public static ManjuuGameProfile GetGameProfile(string gameBiz) => gameBiz switch
    {
        "azurpromilia_cn" => ChinaAzurPromilia,
        "azurpromilia_global" => GlobalAzurPromilia,
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Manjuu game."),
    };


    /// <summary>
    /// 本地元数据与官方启动器共用的注册表路径。
    /// </summary>
    public static string GetRegistryPath(string gameBiz)
    {
        ManjuuGameProfile profile = GetGameProfile(gameBiz);
        return $@"HKEY_CURRENT_USER\SOFTWARE\AzurPromilia\{profile.GameId}_{profile.ChannelCode}";
    }


    /// <summary>
    /// 接口签名：MD5(timestamp + queryString + utoken + appId + channelCode + secretKey)。
    /// </summary>
    public static string Sign(string timestamp, string queryString, string? utoken, string appId, string channelCode, string secretKey)
    {
        string source = string.Concat(timestamp, queryString, utoken ?? "", appId, channelCode, secretKey);
        return Convert.ToHexStringLower(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(source)));
    }
}

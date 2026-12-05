namespace Starward.Core.Manjuu;

/// <summary>
/// 蛮啾渠道下的单个游戏条目（占位实现，内置清单）。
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
    string DisplayName);


/// <summary>
/// 蛮啾国服渠道与内置游戏清单（占位）。
/// 说明：蛮啾接口为单游戏模型（launcherId 绑定游戏），不存在列表接口；
/// 国际服由 JIMI / Yostar / Nexon 分别代理，接口尚未接入，暂以国服占位。
/// </summary>
public static class ManjuuGameConstants
{
    public const string ApiBaseUrl = "https://api-grp.manjuu.com";

    public const string ApiBackupBaseUrl = "https://api-grp-l2.manjuu.com";

    /// <summary>国服官服启动器 launcherId（C000）。</summary>
    public const string ChinaLauncherId = "93cdd43e096046138053253dc56d3562";

    /// <summary>启动器 appId（与游戏内 SDK 的 353 不同）。</summary>
    public const string LauncherAppId = "354";

    public const string ChannelCode = "C000";

    public const string SubChannelCode = "SC000";

    /// <summary>接口签名密钥，来自官方启动器配置。</summary>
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
        "蓝色星原：旅谣");


    public static IReadOnlyList<ManjuuGameProfile> GameProfiles { get; } =
    [
        ChinaAzurPromilia,
    ];


    /// <summary>
    /// 接口签名：MD5(timestamp + queryString + utoken + appId + channelCode + secretKey)。
    /// </summary>
    public static string Sign(string timestamp, string queryString, string? utoken, string appId, string channelCode, string secretKey)
    {
        string source = string.Concat(timestamp, queryString, utoken ?? "", appId, channelCode, secretKey);
        return Convert.ToHexStringLower(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(source)));
    }
}

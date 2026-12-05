namespace Starward.Core.Hypergryph;

/// <summary>
/// 鹰角渠道下的单个游戏条目（占位实现，内置清单）。
/// </summary>
public sealed record HypergryphGameProfile(
    string GameBiz,
    string LauncherAppCode,
    string GameAppCode,
    string Channel,
    string SubChannel,
    string BatchProxyUrl,
    string WebBatchProxyUrl,
    string DisplayName,
    string ExeName);


/// <summary>
/// 鹰角国服 / 国际服渠道与内置游戏清单（占位）。
/// 说明：鹰角没有公开的「游戏列表」HTTP 接口，启动器内的 allGamesList 由客户端内部维护，
/// 因此这里使用内置清单，官方 API 仅用于校验单个游戏的版本与安装包。
/// </summary>
public static class HypergryphGameConstants
{
    public const string ChinaBatchProxyUrl = "https://launcher.hypergryph.com/api/proxy/batch_proxy";

    public const string GlobalBatchProxyUrl = "https://launcher.gryphline.com/api/proxy/batch_proxy";

    public const string ChinaWebBatchProxyUrl = "https://launcher.hypergryph.com/api/proxy/web/batch_proxy";

    public const string GlobalWebBatchProxyUrl = "https://launcher.gryphline.com/api/proxy/web/batch_proxy";

    public const string ChinaLauncherAppCode = "abYeZZ16BPluCFyT";

    public const string GlobalLauncherAppCode = "TiaytKBUIEdoEwRT";


    public static HypergryphGameProfile ChinaArknights { get; } = new(
        "arknights_cn",
        ChinaLauncherAppCode,
        "GzD1CpaWgmSq1wew",
        "1",
        "1",
        ChinaBatchProxyUrl,
        ChinaWebBatchProxyUrl,
        "明日方舟",
        "Arknights.exe");

    public static HypergryphGameProfile ChinaEndfield { get; } = new(
        "endfield_cn",
        ChinaLauncherAppCode,
        "6LL0KJuqHBVz33WK",
        "1",
        "1",
        ChinaBatchProxyUrl,
        ChinaWebBatchProxyUrl,
        "明日方舟：终末地",
        "Endfield.exe");

    public static HypergryphGameProfile GlobalEndfield { get; } = new(
        "endfield_global",
        GlobalLauncherAppCode,
        "YDUTE5gscDZ229CW",
        "6",
        "6",
        GlobalBatchProxyUrl,
        GlobalWebBatchProxyUrl,
        "Arknights: Endfield",
        "Endfield.exe");


    public static IReadOnlyList<HypergryphGameProfile> GameProfiles { get; } =
    [
        ChinaArknights,
        ChinaEndfield,
        GlobalEndfield,
    ];


    public static HypergryphGameProfile GetProfile(string gameBiz) => gameBiz switch
    {
        "arknights_cn" => ChinaArknights,
        "endfield_cn" => ChinaEndfield,
        "endfield_global" => GlobalEndfield,
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Hypergryph game."),
    };


    /// <summary>
    /// 明日方舟的游戏内公告页面（ak-webview 的 H5，公开可访问）。
    /// </summary>
    public const string ArknightsBulletinPageUrl = "https://ak-webview.hypergryph.com/?target=Windows";

    public static bool IsArknights(string gameBiz) => gameBiz is "arknights_cn";
}

using System.Text.Json;

namespace Starward.Core.WutheringWaves;

/// <summary>
/// 《鸣潮》（Wuthering Waves，库洛游戏）渠道配置与安装目录识别。
/// 官方启动器将游戏本体安装在安装根目录的 Wuthering Waves Game 下，
/// 游戏进程为 Client\Binaries\Win64\Client-Win64-Shipping.exe。
/// 安装、更新、抽卡记录与日常由官方启动器负责，Starward 仅做识别、定位与启动。
/// </summary>
public static class WutheringWavesGame
{
    public const string ChinaGameBiz = "kirara_cn";

    public const string GlobalGameBiz = "kirara_global";

    public const string ExecutableName = "Client-Win64-Shipping.exe";

    public const string GameDirectoryName = "Wuthering Waves Game";

    public const string LauncherConfigFileName = "launcherDownloadConfig.json";

    public const string LauncherConfigDirectoryName = "launcherDownloadConfig";

    public const string ChinaAppId = "10003";

    public const string BilibiliAppId = "10004";

    public const string GlobalAppId = "50004";

    /// <summary>
    /// 默认下载 HD 组合包（common + hd）。
    /// </summary>
    public const string DefaultResourceTier = "hd";


    /// <summary>
    /// 官方启动器 index.json 地址。appKey 由库洛在更换大版本时轮换，
    /// 当前值对应 3.8+ 的 &lt;appId&gt;_&lt;appKey&gt;/&lt;gameId&gt;/&lt;channel&gt;/index.json 结构。
    /// </summary>
    public static IReadOnlyList<string> GetIndexUrls(GameBiz gameBiz) => gameBiz.Value switch
    {
        ChinaGameBiz =>
        [
            "https://prod-cn-alicdn-gamestarter.kurogame.com/launcher/game/10003_oLNgHF1CESo51DGHN2odtp40e3oI1HfZ/G152/official/index.json",
            "https://prod-volcdn-gamestarter.kurogame.xyz/launcher/game/10003_oLNgHF1CESo51DGHN2odtp40e3oI1HfZ/G152/official/index.json",
        ],
        GlobalGameBiz =>
        [
            "https://prod-alicdn-gamestarter.kurogame.com/launcher/game/50004_P7xcUZnEr1AXIGON25E6KjpOgTlVrg6e/G153/official/index.json",
            "https://prod-volcdn-gamestarter.kurogame.net/launcher/game/50004_P7xcUZnEr1AXIGON25E6KjpOgTlVrg6e/G153/official/index.json",
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Wuthering Waves game."),
    };


    public static string GetAppId(GameBiz gameBiz) => gameBiz.Value switch
    {
        ChinaGameBiz => ChinaAppId,
        GlobalGameBiz => GlobalAppId,
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Wuthering Waves game."),
    };


    /// <summary>
    /// 鸣潮 3.7+ 启动客户端时必须通过 -krqlv=&lt;tier&gt; 告知当前使用的资源档位，
    /// 否则会以 “kuro: Use launcher to start game!” 断言退出。
    /// 优先按 launcherDownloadConfig.json 的 bundles 判断已安装档位，其次检查 Client\Content 下的档位目录。
    /// </summary>
    public static string GetInstalledResourceTier(string installPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(installPath))
            {
                return DefaultResourceTier;
            }
            string gameRoot = NormalizeGameRoot(installPath);
            List<string> tiers = [];
            string configPath = Path.Combine(gameRoot, LauncherConfigFileName);
            if (File.Exists(configPath))
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(configPath));
                if (document.RootElement.TryGetProperty("bundles", out JsonElement bundles) && bundles.ValueKind == JsonValueKind.Object)
                {
                    foreach (JsonProperty property in bundles.EnumerateObject())
                    {
                        string key = property.Name.ToLowerInvariant();
                        if (key is "sd" or "hd" or "uhd" && !tiers.Contains(key))
                        {
                            tiers.Add(key);
                        }
                    }
                }
            }
            if (tiers.Count == 1)
            {
                return tiers[0];
            }
            foreach (string tier in new[] { "hd", "sd", "uhd" })
            {
                string dir = Path.Combine(gameRoot, "Client", "Content", tier.ToUpperInvariant());
                if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any())
                {
                    return tier;
                }
            }
            foreach (string tier in new[] { "hd", "sd", "uhd" })
            {
                if (tiers.Contains(tier))
                {
                    return tier;
                }
            }
        }
        catch { }
        return DefaultResourceTier;
    }


    /// <summary>
    /// 官方启动器公告与轮播数据地址（含备用 CDN）。国服与国际服都提供 zh-Hans.json。
    /// </summary>
    public static IReadOnlyList<string> GetInformationUrls(GameBiz gameBiz) => gameBiz.Value switch
    {
        ChinaGameBiz =>
        [
            "https://prod-cn-alicdn-gamestarter.kurogame.com/launcher/app/10003_oLNgHF1CESo51DGHN2odtp40e3oI1HfZ/G152/official/information/zh-Hans.json",
            "https://prod-volcdn-gamestarter.kurogame.xyz/launcher/app/10003_oLNgHF1CESo51DGHN2odtp40e3oI1HfZ/G152/official/information/zh-Hans.json",
        ],
        GlobalGameBiz =>
        [
            "https://prod-alicdn-gamestarter.kurogame.com/launcher/app/50004_P7xcUZnEr1AXIGON25E6KjpOgTlVrg6e/G153/official/information/zh-Hans.json",
            "https://prod-volcdn-gamestarter.kurogame.net/launcher/app/50004_P7xcUZnEr1AXIGON25E6KjpOgTlVrg6e/G153/official/information/zh-Hans.json",
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Wuthering Waves game."),
    };


    /// <summary>
    /// 官方启动器当前版本背景的配置地址，key 来自 index.json 的 config.functionCode.background。
    /// </summary>
    public static IReadOnlyList<string> GetBackgroundUrls(GameBiz gameBiz, string key) => gameBiz.Value switch
    {
        ChinaGameBiz =>
        [
            $"https://prod-cn-alicdn-gamestarter.kurogame.com/launcher/game/10003_oLNgHF1CESo51DGHN2odtp40e3oI1HfZ/G152/official/background/{key}/zh-Hans.json",
            $"https://prod-volcdn-gamestarter.kurogame.xyz/launcher/game/10003_oLNgHF1CESo51DGHN2odtp40e3oI1HfZ/G152/official/background/{key}/zh-Hans.json",
        ],
        GlobalGameBiz =>
        [
            $"https://prod-alicdn-gamestarter.kurogame.com/launcher/game/50004_P7xcUZnEr1AXIGON25E6KjpOgTlVrg6e/G153/official/background/{key}/zh-Hans.json",
            $"https://prod-volcdn-gamestarter.kurogame.net/launcher/game/50004_P7xcUZnEr1AXIGON25E6KjpOgTlVrg6e/G153/official/background/{key}/zh-Hans.json",
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(gameBiz), gameBiz, "Unsupported Wuthering Waves game."),
    };


    /// <summary>
    /// 某个档位需要下载的资源包列表，优先取 index.json 的 bundles 配置，
    /// 缺失时回退到 common + 档位。
    /// </summary>
    public static IReadOnlyList<string> GetBundlePacks(WutheringWavesLauncherIndex index, string tier = DefaultResourceTier)
    {
        if (index.Bundles.TryGetValue(tier, out WutheringWavesBundle? bundle)
            && bundle.ResourcePacks.Count > 0)
        {
            return bundle.ResourcePacks;
        }
        return ["common", tier.ToLowerInvariant()];
    }


    public static bool IsWutheringWaves(GameBiz gameBiz) => gameBiz.Value is ChinaGameBiz or GlobalGameBiz;


    public static bool IsWutheringWaves(string? gameBiz) => gameBiz is ChinaGameBiz or GlobalGameBiz;


    /// <summary>
    /// 定位游戏本体：兼容官方启动器安装根目录（包含 Wuthering Waves Game）与直接选择游戏根目录（包含 Client）。
    /// </summary>
    public static string GetExecutablePath(string installPath)
    {
        foreach (string candidate in GetExecutableCandidates(installPath))
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }
        return Path.Combine(installPath, GameDirectoryName, "Client", "Binaries", "Win64", ExecutableName);
    }


    public static IEnumerable<string> GetExecutableCandidates(string installPath)
    {
        yield return Path.Combine(installPath, GameDirectoryName, "Client", "Binaries", "Win64", ExecutableName);
        yield return Path.Combine(installPath, "Client", "Binaries", "Win64", ExecutableName);
    }


    /// <summary>
    /// 将官方启动器安装根目录（包含 Wuthering Waves Game）、游戏根目录（包含 Client）
    /// 或 exe 所在目录（Client\Binaries\Win64）统一为包含 Client 的游戏根目录。
    /// </summary>
    public static string NormalizeGameRoot(string path)
    {
        try
        {
            string full = Path.GetFullPath(path);
            if (File.Exists(Path.Combine(full, "Client", "Binaries", "Win64", ExecutableName)))
            {
                return full;
            }
            string nested = Path.Combine(full, GameDirectoryName);
            if (File.Exists(Path.Combine(nested, "Client", "Binaries", "Win64", ExecutableName)))
            {
                return nested;
            }
            DirectoryInfo info = new(full);
            if (info.Name.Equals("Win64", StringComparison.OrdinalIgnoreCase)
                && info.Parent?.Name.Equals("Binaries", StringComparison.OrdinalIgnoreCase) is true
                && info.Parent?.Parent?.Name.Equals("Client", StringComparison.OrdinalIgnoreCase) is true
                && info.Parent?.Parent?.Parent is DirectoryInfo gameRoot)
            {
                return gameRoot.FullName;
            }
            if (info.Name.Equals("Client", StringComparison.OrdinalIgnoreCase) && info.Parent is DirectoryInfo parent)
            {
                return parent.FullName;
            }
        }
        catch { }
        return path;
    }


    /// <summary>
    /// 识别游戏渠道：cn（国服）、bilibili（B 站服）、global（国际服）。
    /// 优先读取官方启动器写入的 launcherDownloadConfig.json 的 appId，
    /// 缺失时回退到 Client\Binaries\Win64\ThirdParty 下的 SDK 目录。
    /// </summary>
    public static string? DetectChannel(string path)
    {
        try
        {
            string gameRoot = NormalizeGameRoot(path);
            string? launcherRoot = Directory.GetParent(gameRoot)?.FullName;
            foreach (string? dir in new[] { gameRoot, launcherRoot })
            {
                if (string.IsNullOrWhiteSpace(dir))
                {
                    continue;
                }
                string? channel = TryReadChannelFromFile(Path.Combine(dir, LauncherConfigFileName));
                if (channel is not null)
                {
                    return channel;
                }
                string configDirectory = Path.Combine(dir, LauncherConfigDirectoryName);
                if (Directory.Exists(configDirectory))
                {
                    int count = 0;
                    foreach (string file in Directory.EnumerateFiles(configDirectory, "*.json", SearchOption.TopDirectoryOnly))
                    {
                        if (++count > 8)
                        {
                            break;
                        }
                        channel = TryReadChannelFromFile(file);
                        if (channel is not null)
                        {
                            return channel;
                        }
                    }
                }
            }
            string thirdParty = Path.Combine(gameRoot, "Client", "Binaries", "Win64", "ThirdParty");
            if (Directory.Exists(Path.Combine(thirdParty, "KrPcSdk_Global")))
            {
                return "global";
            }
            if (Directory.Exists(Path.Combine(thirdParty, "KrPcSdk_Mainland")))
            {
                string res = Path.Combine(thirdParty, "KrPcSdk_Mainland", "KRSDKRes");
                if (Directory.Exists(Path.Combine(res, "Bilibili")) || File.Exists(Path.Combine(res, "Bilibili")))
                {
                    return "bilibili";
                }
                return "cn";
            }
        }
        catch { }
        return null;
    }


    private static string? TryReadChannelFromFile(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }
            FileInfo info = new(path);
            if (info.Length > 1024 * 1024)
            {
                return null;
            }
            using FileStream fs = File.OpenRead(path);
            using JsonDocument document = JsonDocument.Parse(fs);
            return FindChannel(document.RootElement);
        }
        catch
        {
            return null;
        }
    }


    private static string? FindChannel(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (JsonProperty property in element.EnumerateObject())
                {
                    if (property.Name.Equals("appId", StringComparison.OrdinalIgnoreCase))
                    {
                        string value = property.Value.ValueKind switch
                        {
                            JsonValueKind.Number => property.Value.GetRawText(),
                            JsonValueKind.String => property.Value.GetString() ?? "",
                            _ => "",
                        };
                        switch (value)
                        {
                            case ChinaAppId:
                                return "cn";
                            case BilibiliAppId:
                                return "bilibili";
                            case GlobalAppId:
                                return "global";
                        }
                    }
                    string? channel = FindChannel(property.Value);
                    if (channel is not null)
                    {
                        return channel;
                    }
                }
                break;
            case JsonValueKind.Array:
                foreach (JsonElement item in element.EnumerateArray())
                {
                    string? channel = FindChannel(item);
                    if (channel is not null)
                    {
                        return channel;
                    }
                }
                break;
        }
        return null;
    }
}

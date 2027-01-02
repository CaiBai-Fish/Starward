using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.WutheringWaves;

/// <summary>
/// 鸣潮官方启动器下发的 index.json（3.8+ 结构）。
/// </summary>
public sealed class WutheringWavesLauncherIndex
{
    [JsonPropertyName("cdnList")]
    public List<WutheringWavesCdnNode> CdnList { get; set; } = [];

    [JsonPropertyName("resourcePacks")]
    public Dictionary<string, WutheringWavesResourcePack> ResourcePacks { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("bundles")]
    public Dictionary<string, WutheringWavesBundle> Bundles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("config")]
    public WutheringWavesLauncherConfig? Config { get; set; }
}


public sealed class WutheringWavesLauncherConfig
{
    [JsonPropertyName("functionCode")]
    public Dictionary<string, string>? FunctionCode { get; set; }
}


public sealed class WutheringWavesCdnNode
{
    [JsonPropertyName("url")]
    public string Url { get; set; } = "";
}


public sealed class WutheringWavesResourcePack
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("indexFile")]
    public string IndexFile { get; set; } = "";

    [JsonPropertyName("indexFileMd5")]
    public string? IndexFileMd5 { get; set; }

    [JsonPropertyName("baseUrl")]
    public string BaseUrl { get; set; } = "";

    [JsonPropertyName("size")]
    public long Size { get; set; }
}


public sealed class WutheringWavesBundle
{
    [JsonPropertyName("resourcePacks")]
    public List<string> ResourcePacks { get; set; } = [];
}


public sealed class WutheringWavesManifest
{
    [JsonPropertyName("resource")]
    public List<WutheringWavesManifestFile> Resource { get; set; } = [];
}


public sealed class WutheringWavesManifestFile
{
    [JsonPropertyName("dest")]
    public string Dest { get; set; } = "";

    [JsonPropertyName("md5")]
    public string Md5 { get; set; } = "";

    [JsonPropertyName("size")]
    public long Size { get; set; }
}


/// <summary>
/// 鸣潮官方启动器清单客户端：index.json 与各分包 indexFile.json 的下载、MD5 校验与解析。
/// </summary>
public static class WutheringWavesManifestClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };


    public static async Task<WutheringWavesLauncherIndex> GetLauncherIndexAsync(HttpClient httpClient, GameBiz gameBiz, CancellationToken cancellationToken = default)
    {
        Exception? lastError = null;
        foreach (string url in WutheringWavesGame.GetIndexUrls(gameBiz))
        {
            try
            {
                using HttpResponseMessage response = await httpClient.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();
                await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                return await JsonSerializer.DeserializeAsync<WutheringWavesLauncherIndex>(stream, JsonOptions, cancellationToken)
                    ?? throw new InvalidDataException("Empty Wuthering Waves launcher index.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }
        throw new InvalidOperationException("无法获取鸣潮启动器索引。", lastError);
    }


    public static async Task<(WutheringWavesResourcePack Pack, WutheringWavesManifest Manifest, string CdnBase)> GetManifestAsync(HttpClient httpClient, WutheringWavesLauncherIndex index, string packName, CancellationToken cancellationToken = default)
    {
        if (!index.ResourcePacks.TryGetValue(packName, out WutheringWavesResourcePack? pack))
        {
            throw new InvalidDataException($"Wuthering Waves launcher index has no resource pack: {packName}");
        }
        List<string> nodes = index.CdnList.Select(x => x.Url).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        if (nodes.Count == 0)
        {
            throw new InvalidDataException("Wuthering Waves launcher index has no CDN node.");
        }
        Exception? lastError = null;
        foreach (string node in nodes)
        {
            try
            {
                string url = CombineUrl(node, pack.IndexFile);
                byte[] bytes = await httpClient.GetByteArrayAsync(url, cancellationToken);
                if (!string.IsNullOrWhiteSpace(pack.IndexFileMd5))
                {
                    string actual = Convert.ToHexStringLower(System.Security.Cryptography.MD5.HashData(bytes));
                    if (!string.Equals(actual, pack.IndexFileMd5, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException($"Wuthering Waves manifest MD5 mismatch: {packName} expected {pack.IndexFileMd5}, actual {actual}");
                    }
                }
                WutheringWavesManifest manifest = JsonSerializer.Deserialize<WutheringWavesManifest>(bytes, JsonOptions)
                    ?? throw new InvalidDataException("Empty Wuthering Waves manifest.");
                return (pack, manifest, node);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }
        throw new InvalidOperationException($"无法获取鸣潮资源清单：{packName}", lastError);
    }


    /// <summary>
    /// 拼接 CDN 地址：节点根地址 + baseUrl + 相对路径。
    /// </summary>
    public static string CombineUrl(string node, string relativePath)
    {
        string left = node.TrimEnd('/');
        string right = relativePath.TrimStart('/');
        return $"{left}/{right}";
    }


    public static string GetFileUrl(string cdnNode, WutheringWavesResourcePack pack, WutheringWavesManifestFile file)
    {
        string baseUrl = pack.BaseUrl.Trim('/');
        string dest = file.Dest.Replace('\\', '/').TrimStart('/');
        return CombineUrl(cdnNode, string.IsNullOrEmpty(baseUrl) ? dest : $"{baseUrl}/{dest}");
    }
}

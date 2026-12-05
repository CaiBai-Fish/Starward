using System.Text.Json.Serialization;

namespace Starward.Core.Yostar;

public sealed class YostarGameConfig
{
    public string LowestVersion { get; set; } = "";

    public string LatestVersion { get; set; } = "";

    public string LatestFilePath { get; set; } = "";

    public string StartExeName { get; set; } = "";

    public List<string> StartParams { get; set; } = [];

    public string DecompressionSize { get; set; } = "";

    public string UninstallScript { get; set; } = "";


    public bool IsEmpty => string.IsNullOrWhiteSpace(LatestVersion);
}


public sealed class YostarCdnInfo
{
    public string PrimaryCdn { get; set; } = "";

    public string BackupCdn { get; set; } = "";
}


public sealed class YostarManifest
{
    public string Source { get; set; } = "";

    public List<YostarManifestFile> Files { get; set; } = [];
}


public sealed class YostarManifestFile
{
    public string Path { get; set; } = "";

    public string Hash { get; set; } = "";

    public long Size { get; set; }
}


/// <summary>
/// 运营资讯：轮播图与新闻分组。
/// </summary>
public sealed class YostarOperationsResource
{
    public bool BannerLoop { get; set; }

    public List<YostarOperationsBanner> Banners { get; set; } = [];

    public List<YostarNewsGroup> NewsGroups { get; set; } = [];
}


public sealed class YostarOperationsBanner
{
    [JsonPropertyName("banner_img")]
    public string BannerImage { get; set; } = "";

    [JsonPropertyName("jump_url")]
    public string JumpUrl { get; set; } = "";
}


public sealed class YostarNewsGroup
{
    [JsonPropertyName("typeLabel")]
    public string TypeLabel { get; set; } = "";

    [JsonPropertyName("rows")]
    public List<YostarNewsItem> Rows { get; set; } = [];
}


public sealed class YostarNewsItem
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("link")]
    public string Link { get; set; } = "";

    [JsonPropertyName("thumbnail")]
    public string Thumbnail { get; set; } = "";

    [JsonPropertyName("publishTime")]
    public long PublishTime { get; set; }

    [JsonPropertyName("typeLabel")]
    public string TypeLabel { get; set; } = "";
}


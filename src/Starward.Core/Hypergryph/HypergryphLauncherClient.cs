using System.Net.Http.Json;
using System.Text.Json;

namespace Starward.Core.Hypergryph;

/// <summary>
/// 鹰角启动器接口客户端（占位实现，仅覆盖版本、背景与公告）。
/// </summary>
public sealed class HypergryphLauncherClient
{
    private readonly HttpClient _httpClient;

    public HypergryphLauncherClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }


    public async Task<HypergryphLatestGame> GetLatestGameAsync(
        HypergryphGameProfile profile,
        string? localVersion = null,
        CancellationToken cancellationToken = default)
    {
        var request = new HypergryphBatchProxyRequest
        {
            Sequence = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(),
            ProxyRequests =
            [
                new HypergryphProxyRequest
                {
                    LatestGameRequest = new HypergryphLatestGameRequest
                    {
                        AppCode = profile.GameAppCode,
                        Channel = profile.Channel,
                        LauncherAppCode = profile.LauncherAppCode,
                        SubChannel = profile.SubChannel,
                        Version = localVersion ?? "",
                    },
                },
            ],
        };

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(profile.BatchProxyUrl, request, cancellationToken);
        response.EnsureSuccessStatusCode();
        HypergryphBatchProxyResponse? result = await response.Content.ReadFromJsonAsync<HypergryphBatchProxyResponse>(cancellationToken);
        return result?.ProxyResponses.FirstOrDefault(x => x.Kind is "get_latest_game")?.LatestGame
            ?? throw new InvalidDataException($"鹰角接口未返回 {profile.GameBiz} 的版本信息。");
    }


    /// <summary>
    /// 主背景图 URL（官方接口返回为空时返回 null）。
    /// </summary>
    public async Task<string?> GetMainBackgroundUrlAsync(
        HypergryphGameProfile profile,
        string? language = null,
        CancellationToken cancellationToken = default)
    {
        HypergryphLauncherContent content = await GetContentAsync(profile, language, cancellationToken);
        return content.MainBackgroundUrl;
    }


    /// <summary>
    /// 主背景图与动态背景视频（官方接口返回为空时返回 null）。
    /// </summary>
    public async Task<(string? Url, string? VideoUrl)> GetMainBackgroundAsync(
        HypergryphGameProfile profile,
        string? language = null,
        CancellationToken cancellationToken = default)
    {
        HypergryphLauncherContent content = await GetContentAsync(profile, language, cancellationToken);
        return (content.MainBackgroundUrl, content.MainBackgroundVideoUrl);
    }


    /// <summary>
    /// 启动器内容（主背景、轮播、公告）。
    /// </summary>
    public async Task<HypergryphLauncherContent> GetContentAsync(
        HypergryphGameProfile profile,
        string? language = null,
        CancellationToken cancellationToken = default)
    {
        var contentRequest = new HypergryphWebContentRequest
        {
            AppCode = profile.GameAppCode,
            Language = language ?? "zh-cn",
            Channel = profile.Channel,
            SubChannel = profile.SubChannel,
        };
        var request = new HypergryphWebBatchProxyRequest
        {
            ProxyRequests =
            [
                new HypergryphWebProxyRequest { Kind = "get_main_bg_image", MainBackgroundRequest = contentRequest },
                new HypergryphWebProxyRequest { Kind = "get_banner", BannerRequest = contentRequest },
                new HypergryphWebProxyRequest { Kind = "get_announcement", AnnouncementRequest = contentRequest },
            ],
        };

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(profile.WebBatchProxyUrl, request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        return ParseContent(document.RootElement);
    }


    private static HypergryphLauncherContent ParseContent(JsonElement root)
    {
        var content = new HypergryphLauncherContent();
        if (!root.TryGetProperty("proxy_rsps", out JsonElement responses) || responses.ValueKind is not JsonValueKind.Array)
        {
            return content;
        }
        foreach (JsonElement item in responses.EnumerateArray())
        {
            if (!item.TryGetProperty("kind", out JsonElement kindElement))
            {
                continue;
            }
            string kind = kindElement.GetString() ?? "";
            if (kind is "get_main_bg_image"
                && item.TryGetProperty("get_main_bg_image_rsp", out JsonElement bgResponse)
                && bgResponse.TryGetProperty("main_bg_image", out JsonElement mainBackground))
            {
                if (mainBackground.TryGetProperty("url", out JsonElement url) && url.GetString() is string backgroundUrl)
                {
                    content.MainBackgroundUrl = backgroundUrl;
                }
                if (mainBackground.TryGetProperty("video_url", out JsonElement videoUrl) && videoUrl.GetString() is string backgroundVideoUrl)
                {
                    content.MainBackgroundVideoUrl = backgroundVideoUrl;
                }
            }
            else if (kind is "get_banner"
                && item.TryGetProperty("get_banner_rsp", out JsonElement bannerResponse)
                && bannerResponse.TryGetProperty("banners", out JsonElement banners)
                && banners.ValueKind is JsonValueKind.Array)
            {
                foreach (JsonElement banner in banners.EnumerateArray())
                {
                    content.Banners.Add(new HypergryphBanner
                    {
                        Url = banner.TryGetProperty("url", out JsonElement u) ? u.GetString() ?? "" : "",
                        JumpUrl = banner.TryGetProperty("jump_url", out JsonElement j) ? j.GetString() ?? "" : "",
                    });
                }
            }
            else if (kind is "get_announcement"
                && item.TryGetProperty("get_announcement_rsp", out JsonElement announcementResponse)
                && announcementResponse.TryGetProperty("tabs", out JsonElement tabs)
                && tabs.ValueKind is JsonValueKind.Array)
            {
                foreach (JsonElement tab in tabs.EnumerateArray())
                {
                    var content2 = new HypergryphAnnouncementTab
                    {
                        TabName = tab.TryGetProperty("tabName", out JsonElement n) ? n.GetString() ?? "" : "",
                    };
                    if (tab.TryGetProperty("announcements", out JsonElement announcements) && announcements.ValueKind is JsonValueKind.Array)
                    {
                        foreach (JsonElement announcement in announcements.EnumerateArray())
                        {
                            content2.Announcements.Add(new HypergryphAnnouncement
                            {
                                Content = announcement.TryGetProperty("content", out JsonElement c) ? c.GetString() ?? "" : "",
                                JumpUrl = announcement.TryGetProperty("jump_url", out JsonElement ju) ? ju.GetString() ?? "" : "",
                            });
                        }
                    }
                    content.AnnouncementTabs.Add(content2);
                }
            }
        }
        return content;
    }
}


public sealed class HypergryphLauncherContent
{
    public string? MainBackgroundUrl { get; set; }

    public string? MainBackgroundVideoUrl { get; set; }

    public List<HypergryphBanner> Banners { get; set; } = [];

    public List<HypergryphAnnouncementTab> AnnouncementTabs { get; set; } = [];
}


public sealed class HypergryphBanner
{
    public string Url { get; set; } = "";

    public string JumpUrl { get; set; } = "";
}


public sealed class HypergryphAnnouncementTab
{
    public string TabName { get; set; } = "";

    public List<HypergryphAnnouncement> Announcements { get; set; } = [];
}


public sealed class HypergryphAnnouncement
{
    public string Content { get; set; } = "";

    public string JumpUrl { get; set; } = "";
}


internal sealed class HypergryphWebBatchProxyRequest
{
    [System.Text.Json.Serialization.JsonPropertyName("proxy_reqs")]
    public List<HypergryphWebProxyRequest> ProxyRequests { get; set; } = [];
}


internal sealed class HypergryphWebProxyRequest
{
    [System.Text.Json.Serialization.JsonPropertyName("kind")]
    public string Kind { get; set; } = "";

    [System.Text.Json.Serialization.JsonPropertyName("get_main_bg_image_req")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public HypergryphWebContentRequest? MainBackgroundRequest { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("get_banner_req")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public HypergryphWebContentRequest? BannerRequest { get; set; }

    [System.Text.Json.Serialization.JsonPropertyName("get_announcement_req")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public HypergryphWebContentRequest? AnnouncementRequest { get; set; }
}


internal sealed class HypergryphWebContentRequest
{
    [System.Text.Json.Serialization.JsonPropertyName("appcode")]
    public string AppCode { get; set; } = "";

    [System.Text.Json.Serialization.JsonPropertyName("language")]
    public string Language { get; set; } = "";

    [System.Text.Json.Serialization.JsonPropertyName("channel")]
    public string Channel { get; set; } = "";

    [System.Text.Json.Serialization.JsonPropertyName("sub_channel")]
    public string SubChannel { get; set; } = "";

    [System.Text.Json.Serialization.JsonPropertyName("platform")]
    public string Platform { get; set; } = "Windows";

    [System.Text.Json.Serialization.JsonPropertyName("source")]
    public string Source { get; set; } = "launcher";
}

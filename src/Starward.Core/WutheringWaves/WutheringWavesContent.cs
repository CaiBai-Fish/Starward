using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.WutheringWaves;

/// <summary>
/// 鸣潮官方启动器公告与轮播数据（/information/zh-Hans.json）。
/// </summary>
public sealed class WutheringWavesInformation
{
    [JsonPropertyName("guidance")]
    public WutheringWavesGuidance? Guidance { get; set; }

    [JsonPropertyName("slideshow")]
    public List<WutheringWavesSlide> Slideshow { get; set; } = [];
}


public sealed class WutheringWavesGuidance
{
    [JsonPropertyName("notice")]
    public WutheringWavesGuidanceGroup? Notice { get; set; }

    [JsonPropertyName("activity")]
    public WutheringWavesGuidanceGroup? Activity { get; set; }

    [JsonPropertyName("news")]
    public WutheringWavesGuidanceGroup? News { get; set; }
}


public sealed class WutheringWavesGuidanceGroup
{
    [JsonPropertyName("functionSwitch")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int FunctionSwitch { get; set; }

    [JsonPropertyName("contents")]
    public List<WutheringWavesGuidanceItem> Contents { get; set; } = [];
}


public sealed class WutheringWavesGuidanceItem
{
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    [JsonPropertyName("jumpUrl")]
    public string? JumpUrl { get; set; }

    [JsonPropertyName("time")]
    public string? Time { get; set; }
}


public sealed class WutheringWavesSlide
{
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("jumpUrl")]
    public string? JumpUrl { get; set; }

    [JsonPropertyName("md5")]
    public string? Md5 { get; set; }

    [JsonPropertyName("carouselNotes")]
    public string? CarouselNotes { get; set; }
}


public sealed class WutheringWavesBackground
{
    public string Poster { get; set; } = "";

    public string? Video { get; set; }

    public string? Slogan { get; set; }
}


public static class WutheringWavesContentClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };


    public static async Task<WutheringWavesInformation?> GetInformationAsync(HttpClient httpClient, GameBiz gameBiz, CancellationToken cancellationToken = default)
    {
        Exception? lastError = null;
        foreach (string url in WutheringWavesGame.GetInformationUrls(gameBiz))
        {
            try
            {
                using HttpResponseMessage response = await httpClient.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();
                await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                return await JsonSerializer.DeserializeAsync<WutheringWavesInformation>(stream, JsonOptions, cancellationToken);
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
        throw new InvalidOperationException("无法获取鸣潮启动器公告。", lastError);
    }


    /// <summary>
    /// 官方启动器当前背景：先读 index.json 的 config.functionCode.background 取得配置 key，
    /// 再请求 background/&lt;key&gt;/zh-Hans.json，返回首帧海报、动态视频与版本标语图层。
    /// </summary>
    public static async Task<WutheringWavesBackground?> GetBackgroundAsync(HttpClient httpClient, GameBiz gameBiz, CancellationToken cancellationToken = default)
    {
        WutheringWavesLauncherIndex index = await WutheringWavesManifestClient.GetLauncherIndexAsync(httpClient, gameBiz, cancellationToken);
        string? key = null;
        index.Config?.FunctionCode?.TryGetValue("background", out key);
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128 || key.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
        {
            return null;
        }
        Exception? lastError = null;
        foreach (string url in WutheringWavesGame.GetBackgroundUrls(gameBiz, key))
        {
            try
            {
                using HttpResponseMessage response = await httpClient.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();
                await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using System.Text.Json.JsonDocument document = await System.Text.Json.JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                System.Text.Json.JsonElement root = document.RootElement;
                if (root.TryGetProperty("functionSwitch", out System.Text.Json.JsonElement switchElement)
                    && (!switchElement.TryGetInt32(out int functionSwitch) || functionSwitch != 1))
                {
                    return null;
                }
                string backgroundFile = GetString(root, "backgroundFile");
                string firstFrameImage = GetString(root, "firstFrameImage");
                string slogan = GetString(root, "slogan");
                string poster;
                string? video = null;
                if (IsAllowedVideoUrl(backgroundFile))
                {
                    video = backgroundFile;
                    poster = IsAllowedImageUrl(firstFrameImage) ? firstFrameImage : "";
                }
                else if (IsAllowedImageUrl(backgroundFile))
                {
                    poster = backgroundFile;
                }
                else
                {
                    poster = IsAllowedImageUrl(firstFrameImage) ? firstFrameImage : "";
                }
                if (string.IsNullOrWhiteSpace(poster) && string.IsNullOrWhiteSpace(video))
                {
                    return null;
                }
                return new WutheringWavesBackground
                {
                    Poster = poster,
                    Video = video,
                    Slogan = IsAllowedImageUrl(slogan) ? slogan : null,
                };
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
        throw new InvalidOperationException("无法获取鸣潮启动器背景。", lastError);
    }


    private static string GetString(System.Text.Json.JsonElement element, string name)
    {
        return element.TryGetProperty(name, out System.Text.Json.JsonElement value) && value.ValueKind == System.Text.Json.JsonValueKind.String
            ? value.GetString()?.Trim() ?? ""
            : "";
    }


    /// <summary>
    /// 官方公告外链只接受 https 地址。
    /// </summary>
    public static bool IsAllowedLink(string? url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && !string.IsNullOrWhiteSpace(uri.Host)
            && uri.Host.Contains('.');
    }


    /// <summary>
    /// 轮播图只接受库洛官方 CDN 或官方社区的图片地址。
    /// </summary>
    public static bool IsAllowedImageUrl(string? url)
    {
        return IsAllowedMediaUrl(url, video: false);
    }


    public static bool IsAllowedVideoUrl(string? url)
    {
        return IsAllowedMediaUrl(url, video: true);
    }


    private static bool IsAllowedMediaUrl(string? url, bool video)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || string.IsNullOrWhiteSpace(uri.Host))
        {
            return false;
        }
        string host = uri.Host;
        string path = uri.AbsolutePath;
        bool community = host.Equals("prod-alicdn-community.kurobbs.com", StringComparison.OrdinalIgnoreCase)
            && path.StartsWith("/window/", StringComparison.OrdinalIgnoreCase);
        bool cdn = (host.EndsWith(".aki-game.com", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".aki-game.net", StringComparison.OrdinalIgnoreCase))
            && path.StartsWith("/launcher/game/", StringComparison.OrdinalIgnoreCase)
            && path.Contains("/assets/", StringComparison.OrdinalIgnoreCase);
        if (!community && !cdn)
        {
            return false;
        }
        string ext = Path.GetExtension(path).ToLowerInvariant();
        return video
            ? ext is ".mp4" or ".webm"
            : ext is ".jpg" or ".jpeg" or ".png" or ".webp";
    }
}

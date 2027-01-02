using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Starward.Core.Yostar;

/// <summary>
/// 明日方舟国际服（Yostar）启动器 API 客户端。
/// 请求头 Authorization：{ head: { game_tag, time, version }, sign: md5(head + body + salt) }
/// </summary>
public sealed class YostarGameClient
{
    private readonly HttpClient _httpClient;

    public YostarGameClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }


    public HttpClient HttpClient => _httpClient;


    private static string CreateAuthorization(YostarGameProfile profile, string data = "")
    {
        long time = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string head = $"{{\"game_tag\":\"{profile.GameTag}\",\"time\":{time},\"version\":\"{profile.LauncherVersion}\"}}";
        string sign = Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(head + data + profile.AuthSalt)));
        return $"{{\"head\":{head},\"sign\":\"{sign}\"}}";
    }


    private async Task<JsonElement> GetDataAsync(YostarGameProfile profile, string path, CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using HttpRequestMessage request = new(HttpMethod.Get, profile.ApiBaseUrl + path)
                {
                    Version = HttpVersion.Version11,
                    VersionPolicy = HttpVersionPolicy.RequestVersionExact,
                };
                request.Headers.TryAddWithoutValidation("Authorization", CreateAuthorization(profile));
                request.Headers.TryAddWithoutValidation("Content-Type", "application/json;charset=UTF-8");
                using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
                response.EnsureSuccessStatusCode();
                await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                JsonElement root = document.RootElement;
                int code = root.TryGetProperty("code", out JsonElement codeElement) ? codeElement.GetInt32() : -1;
                if (code != 200)
                {
                    string message = root.TryGetProperty("msg", out JsonElement msgElement) ? msgElement.GetString() ?? "" : "";
                    throw new InvalidDataException($"Yostar launcher API returned {code}: {message}");
                }
                if (!root.TryGetProperty("data", out JsonElement data))
                {
                    throw new InvalidDataException("Yostar launcher API returned no data.");
                }
                return data.Clone();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
                if (attempt < 3)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
                }
            }
        }
        throw lastError ?? new InvalidDataException("Failed to request Yostar launcher API.");
    }


    public Task<YostarGameConfig> GetGameConfigAsync(CancellationToken cancellationToken = default)
        => GetGameConfigAsync(YostarGameConstants.ArknightsEN, cancellationToken);


    public async Task<YostarGameConfig> GetGameConfigAsync(YostarGameProfile profile, CancellationToken cancellationToken = default)
    {
        JsonElement data = await GetDataAsync(profile, "/api/launcher/game/config", cancellationToken);
        YostarGameConfig config = new()
        {
            LowestVersion = data.TryGetProperty("game_lowest_version", out JsonElement lowest) ? lowest.GetString() ?? "" : "",
            LatestVersion = data.TryGetProperty("game_latest_version", out JsonElement latest) ? latest.GetString() ?? "" : "",
            LatestFilePath = data.TryGetProperty("game_latest_file_path", out JsonElement filePath) ? filePath.GetString() ?? "" : "",
            StartExeName = data.TryGetProperty("game_start_exe_name", out JsonElement exeName) ? exeName.GetString() ?? "" : "",
            DecompressionSize = data.TryGetProperty("decompression_size", out JsonElement decompression) ? decompression.GetString() ?? "" : "",
            UninstallScript = data.TryGetProperty("game_uninstall_script", out JsonElement uninstall) ? uninstall.GetString() ?? "" : "",
        };
        if (data.TryGetProperty("game_start_params", out JsonElement parameters) && parameters.ValueKind is JsonValueKind.Array)
        {
            config.StartParams.AddRange(parameters.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrWhiteSpace(x))!);
        }
        return config;
    }


    /// <summary>
    /// 运营资讯：轮播图与新闻分组（/api/launcher/operations/resource）。
    /// </summary>
    public Task<YostarOperationsResource> GetOperationsResourceAsync(CancellationToken cancellationToken = default)
        => GetOperationsResourceAsync(YostarGameConstants.ArknightsEN, cancellationToken);


    public async Task<YostarOperationsResource> GetOperationsResourceAsync(YostarGameProfile profile, CancellationToken cancellationToken = default)
    {
        JsonElement data = await GetDataAsync(profile, "/api/launcher/operations/resource", cancellationToken);
        YostarOperationsResource resource = new()
        {
            BannerLoop = data.TryGetProperty("banner_loop", out JsonElement loop) && loop.ValueKind is JsonValueKind.True,
        };
        if (data.TryGetProperty("operations_banner_list", out JsonElement banners) && banners.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in banners.EnumerateArray())
            {
                resource.Banners.Add(new YostarOperationsBanner
                {
                    BannerImage = ReadString(item, "banner_img"),
                    JumpUrl = ReadString(item, "jump_url"),
                });
            }
        }
        if (data.TryGetProperty("news_list", out JsonElement newsList)
            && newsList.ValueKind is JsonValueKind.Object
            && newsList.TryGetProperty("data", out JsonElement newsData)
            && newsData.ValueKind is JsonValueKind.Object
            && newsData.TryGetProperty("news", out JsonElement newsGroups)
            && newsGroups.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement groupElement in newsGroups.EnumerateArray())
            {
                YostarNewsGroup group = new()
                {
                    TypeLabel = ReadString(groupElement, "typeLabel"),
                };
                if (groupElement.TryGetProperty("rows", out JsonElement rows) && rows.ValueKind is JsonValueKind.Array)
                {
                    foreach (JsonElement row in rows.EnumerateArray())
                    {
                        group.Rows.Add(new YostarNewsItem
                        {
                            Title = ReadString(row, "title"),
                            Link = ReadString(row, "link"),
                            Thumbnail = ReadString(row, "thumbnail"),
                            PublishTime = row.TryGetProperty("publishTime", out JsonElement time) && time.TryGetInt64(out long publishTime) ? publishTime : 0,
                            TypeLabel = ReadString(row, "typeLabel"),
                        });
                    }
                }
                resource.NewsGroups.Add(group);
            }
        }
        return resource;
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value))
        {
            return "";
        }
        if (value.ValueKind is JsonValueKind.String)
        {
            return value.GetString() ?? "";
        }
        if (value.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in value.EnumerateArray())
            {
                if (item.ValueKind is JsonValueKind.String)
                {
                    return item.GetString() ?? "";
                }
            }
        }
        return "";
    }


    /// <summary>
    /// 启动器背景图 URL。
    /// </summary>
    public Task<string?> GetLauncherBackgroundUrlAsync(CancellationToken cancellationToken = default)
        => GetLauncherBackgroundUrlAsync(YostarGameConstants.ArknightsEN, cancellationToken);


    public async Task<string?> GetLauncherBackgroundUrlAsync(YostarGameProfile profile, CancellationToken cancellationToken = default)
    {
        JsonElement data = await GetDataAsync(profile, "/api/launcher/base/config", cancellationToken);
        return data.TryGetProperty("launcher_background_img", out JsonElement background) ? background.GetString() : null;
    }


    /// <summary>
    /// 下载 CDN（主/备）。
    /// </summary>
    public Task<YostarCdnInfo> GetCdnAsync(CancellationToken cancellationToken = default)
        => GetCdnAsync(YostarGameConstants.ArknightsEN, cancellationToken);


    public async Task<YostarCdnInfo> GetCdnAsync(YostarGameProfile profile, CancellationToken cancellationToken = default)
    {
        JsonElement data = await GetDataAsync(profile, "/api/launcher/advanced/game/download/cdn", cancellationToken);
        return new YostarCdnInfo
        {
            PrimaryCdn = data.TryGetProperty("primary_cdn", out JsonElement primary) ? primary.GetString() ?? "" : "",
            BackupCdn = data.TryGetProperty("back_up_cdn", out JsonElement backup) ? backup.GetString() ?? "" : "",
        };
    }


    /// <summary>
    /// 获取 manifest 的临时签名 URL。
    /// </summary>
    public Task<string> GetManifestUrlAsync(string version, string filePath, CancellationToken cancellationToken = default)
        => GetManifestUrlAsync(YostarGameConstants.ArknightsEN, version, filePath, cancellationToken);


    public async Task<string> GetManifestUrlAsync(YostarGameProfile profile, string version, string filePath, CancellationToken cancellationToken = default)
    {
        string url = $"/api/launcher/game/config/json?version={Uri.EscapeDataString(version)}&file_path={Uri.EscapeDataString(filePath)}";
        JsonElement data = await GetDataAsync(profile, url, cancellationToken);
        return data.TryGetProperty("url", out JsonElement manifestUrl) ? manifestUrl.GetString() ?? "" : "";
    }


    /// <summary>
    /// 拉取 manifest（静态 CDN 文件，无需签名头）。
    /// </summary>
    public async Task<YostarManifest> GetManifestAsync(string url, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using JsonDocument document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        JsonElement root = document.RootElement;
        YostarManifest manifest = new()
        {
            Source = root.TryGetProperty("source", out JsonElement source) ? source.GetString() ?? "" : "",
        };
        if (root.TryGetProperty("file", out JsonElement files) && files.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in files.EnumerateArray())
            {
                string sizeText = item.TryGetProperty("size", out JsonElement size)
                    ? (size.ValueKind is JsonValueKind.String ? size.GetString() ?? "0" : size.GetRawText())
                    : "0";
                manifest.Files.Add(new YostarManifestFile
                {
                    Path = item.TryGetProperty("path", out JsonElement path) ? path.GetString() ?? "" : "",
                    Hash = item.TryGetProperty("hash", out JsonElement hash) ? hash.GetString() ?? "" : "",
                    Size = long.TryParse(sizeText, out long parsed) ? parsed : 0,
                });
            }
        }
        return manifest;
    }


    public Task<YostarManifest> GetLatestManifestAsync(CancellationToken cancellationToken = default)
        => GetLatestManifestAsync(YostarGameConstants.ArknightsEN, cancellationToken);


    public async Task<YostarManifest> GetLatestManifestAsync(YostarGameProfile profile, CancellationToken cancellationToken = default)
    {
        YostarGameConfig config = await GetGameConfigAsync(profile, cancellationToken);
        string url = await GetManifestUrlAsync(profile, config.LatestVersion, config.LatestFilePath, cancellationToken);
        return await GetManifestAsync(url, cancellationToken);
    }


    public static string BuildFileUrl(string cdn, string source, string path)
    {
        // manifest 中存在包含 '#' 等字符的资源文件名，必须编码最后一段，否则会被当作 fragment。
        string relative = $"{source.Trim('/')}/{path.TrimStart('/')}";
        int index = relative.LastIndexOf('/');
        if (index < 0)
        {
            return $"{cdn.TrimEnd('/')}/{Uri.EscapeDataString(relative)}";
        }
        string directory = relative[..index];
        string fileName = relative[(index + 1)..];
        return $"{cdn.TrimEnd('/')}/{directory}/{Uri.EscapeDataString(fileName)}";
    }
}

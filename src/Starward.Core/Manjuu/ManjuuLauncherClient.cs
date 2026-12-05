using System.Net.Http.Json;

namespace Starward.Core.Manjuu;

/// <summary>
/// 蛮啾启动器接口客户端（占位实现，仅覆盖版本获取）。
/// 接口：GET {ApiBaseUrl}/pc-launcher/client/gameversion/config?launcherId=...
/// 请求头携带 timestamp / sign / device-id / grp-* 等字段。
/// </summary>
public sealed class ManjuuLauncherClient
{
    private readonly HttpClient _httpClient;

    public ManjuuLauncherClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }


    public async Task<ManjuuGameVersion> GetLatestVersionAsync(
        ManjuuGameProfile profile,
        CancellationToken cancellationToken = default)
    {
        Dictionary<string, string> query = new()
        {
            ["launcherId"] = profile.LauncherId,
        };
        ManjuuGameInfo? info = await GetAsync<ManjuuGameInfo>(profile, "/pc-launcher/client/gameversion/config", query, cancellationToken);
        return info?.Released ?? throw new InvalidDataException($"蛮啾接口未返回 {profile.GameBiz} 的版本信息。");
    }


    /// <summary>
    /// 启动器内容配置（背景图、轮播、新闻）。
    /// </summary>
    public async Task<ManjuuLauncherContent> GetContentAsync(
        ManjuuGameProfile profile,
        CancellationToken cancellationToken = default)
    {
        Dictionary<string, string> query = new()
        {
            ["launcherId"] = profile.LauncherId,
        };
        ManjuuLauncherContent? content = await GetAsync<ManjuuLauncherContent>(profile, "/pc-launcher/client/launcher/contentconfig", query, cancellationToken);
        return content ?? new ManjuuLauncherContent();
    }


    private async Task<T?> GetAsync<T>(
        ManjuuGameProfile profile,
        string path,
        Dictionary<string, string> query,
        CancellationToken cancellationToken)
    {
        string queryString = string.Join('&', query.Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value)}"));
        string timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
        string sign = ManjuuGameConstants.Sign(timestamp, queryString, "", profile.AppId, profile.ChannelCode, profile.SecretKey);

        Exception? lastError = null;
        foreach (string baseUrl in new[] { profile.ApiBaseUrl, profile.ApiBackupBaseUrl })
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}{path}?{queryString}");
                request.Headers.TryAddWithoutValidation("timestamp", timestamp);
                request.Headers.TryAddWithoutValidation("sign", sign);
                request.Headers.TryAddWithoutValidation("device-id", Guid.NewGuid().ToString());
                request.Headers.TryAddWithoutValidation("grp-app-id", profile.AppId);
                request.Headers.TryAddWithoutValidation("grp-platform", "Launcher");
                request.Headers.TryAddWithoutValidation("grp-channel-code", profile.ChannelCode);
                request.Headers.TryAddWithoutValidation("grp-sub-channel-code", profile.SubChannelCode);
                request.Headers.TryAddWithoutValidation("sdk-version", ManjuuGameConstants.LauncherVersion);
                request.Headers.TryAddWithoutValidation("channel-sdk-version", ManjuuGameConstants.LauncherVersion);
                request.Headers.TryAddWithoutValidation("grp-launcher-version-code", ManjuuGameConstants.LauncherVersion);
                request.Headers.TryAddWithoutValidation("grp-trace-id", Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)));
                request.Headers.TryAddWithoutValidation("lang", "zh-Hans");

                using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
                response.EnsureSuccessStatusCode();
                ManjuuResponse<T>? result = await response.Content.ReadFromJsonAsync<ManjuuResponse<T>>(cancellationToken);
                if (result is null)
                {
                    throw new InvalidDataException("蛮啾接口返回内容为空。");
                }
                if (result.Code != 0)
                {
                    throw new InvalidDataException($"蛮啾接口返回错误：{result.Code} {result.Message}");
                }
                return result.Data;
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
        throw new InvalidDataException("请求蛮啾接口失败。", lastError);
    }
}

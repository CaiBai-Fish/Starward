using System;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Core.Hypergryph;

/// <summary>
/// 鹰角账号绑定信息。
/// </summary>
public sealed record HypergryphBindingAccount(string Uid, string NickName, string ServerName);


/// <summary>
/// 森空岛凭证。
/// </summary>
public sealed record SklandCredential(string Cred, string Token, string UserId);


/// <summary>
/// 鹰角通行证与游戏看板（体力/日常）接口。
/// </summary>
public sealed class HypergryphAccountClient
{
    public const string OAuthGrantApi = "https://as.hypergryph.com/user/oauth2/v2/grant";

    public const string BindingListApi = "https://binding-api-account-prod.hypergryph.com/account/binding/v1/binding_list";

    public const string KanbanApi = "https://launcher.hypergryph.com/api/game/get_kanban";

    private const string OAuthAppCode = "be36d44aa36bfb5b";

    private const string SklandAppCode = "4ca99fa6b56cc2ba";

    private const string SklandGrantApi = "https://as.hypergryph.com/user/oauth2/v2/grant";

    private const string SklandCredApi = "https://zonai.skland.com/api/v1/user/auth/generate_cred_by_code";

    private const string SklandEndfieldCardDetailApi = "https://zonai.skland.com/web/v1/game/endfield/card/detail";

    private const string SklandUserAgent = "Skland/1.32.1 (com.hypergryph.skland; build:103201004; Android 33; ) Okhttp/4.11.0";

    private const string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/125.0.6422.112 Safari/537.36";


    private readonly HttpClient _httpClient = new();


    public HypergryphAccountClient()
    {
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", BrowserUserAgent);
    }


    /// <summary>
    /// 用登录 token 换取 OAuth 凭证。
    /// </summary>
    public async Task<string> GetOAuthTokenAsync(string loginToken, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, OAuthGrantApi);
        request.Content = JsonContent.Create(new { token = loginToken, appCode = OAuthAppCode, type = 1 });
        using JsonDocument document = await SendJsonAsync(request, cancellationToken).ConfigureAwait(false);
        JsonElement root = document.RootElement;
        if (GetInt32(root, "status") != 0 || !root.TryGetProperty("data", out JsonElement data))
        {
            throw new InvalidOperationException("鹰角账号登录状态已失效，请重新登录。");
        }
        string token = GetString(data, "token");
        return !string.IsNullOrWhiteSpace(token)
            ? token
            : throw new InvalidOperationException("鹰角账号授权未返回有效凭证，请重新登录。");
    }


    /// <summary>
    /// 查询账号在指定游戏下绑定的角色。
    /// </summary>
    public async Task<HypergryphBindingAccount?> GetBindingAccountAsync(string gameBiz, string loginToken, CancellationToken cancellationToken = default)
    {
        string oauthToken = await GetOAuthTokenAsync(loginToken, cancellationToken).ConfigureAwait(false);
        string appCode = GetBindingAppCode(gameBiz);
        string url = $"{BindingListApi}?token={Uri.EscapeDataString(oauthToken)}&appCode={appCode}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using JsonDocument document = await SendJsonAsync(request, cancellationToken).ConfigureAwait(false);
        if (!document.RootElement.TryGetProperty("data", out JsonElement data)
            || !data.TryGetProperty("list", out JsonElement list)
            || list.ValueKind is not JsonValueKind.Array)
        {
            return null;
        }
        foreach (JsonElement app in list.EnumerateArray())
        {
            if (!string.Equals(GetString(app, "appCode"), appCode, StringComparison.OrdinalIgnoreCase)
                || !app.TryGetProperty("bindingList", out JsonElement bindings)
                || bindings.ValueKind is not JsonValueKind.Array)
            {
                continue;
            }
            foreach (JsonElement binding in bindings.EnumerateArray())
            {
                if (binding.TryGetProperty("isDeleted", out JsonElement deleted) && deleted.ValueKind is JsonValueKind.True)
                {
                    continue;
                }
                string uid = GetString(binding, "uid");
                if (string.IsNullOrWhiteSpace(uid))
                {
                    continue;
                }
                return new HypergryphBindingAccount(
                    uid,
                    GetString(binding, "nickName"),
                    GetString(binding, "channelName", "官方"));
            }
        }
        return null;
    }


    /// <summary>
    /// 读取游戏看板（体力、日常等实时数据）。
    /// </summary>
    public async Task<JsonDocument> GetKanbanAsync(string gameBiz, string loginToken, string uid, CancellationToken cancellationToken = default)
    {
        string appCode = HypergryphGameConstants.GetProfile(gameBiz).GameAppCode;
        string url = $"{KanbanApi}?game_appcode={Uri.EscapeDataString(appCode)}"
                     + $"&token={Uri.EscapeDataString(loginToken)}"
                     + $"&uid={Uri.EscapeDataString(uid)}"
                     + $"&role_id={Uri.EscapeDataString(uid)}"
                     + "&language=zh-cn";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Referer", "https://launcher.hypergryph.com/");
        request.Headers.TryAddWithoutValidation("Origin", "https://launcher.hypergryph.com");
        return await SendJsonAsync(request, cancellationToken).ConfigureAwait(false);
    }


    /// <summary>
    /// 读取终末地名片详情（含信用余额）。
    /// </summary>
    public async Task<JsonDocument> GetEndfieldCardDetailAsync(string loginToken, string roleId, string serverId, CancellationToken cancellationToken = default)
    {
        SklandCredential credential = await GetSklandCredentialAsync(loginToken, cancellationToken).ConfigureAwait(false);
        string url = $"{SklandEndfieldCardDetailApi}?roleId={Uri.EscapeDataString(roleId)}"
                     + $"&serverId={Uri.EscapeDataString(serverId)}"
                     + $"&userId={Uri.EscapeDataString(credential.UserId)}";
        long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
        string headerJson = $"{{\"platform\":\"\",\"timestamp\":\"{timestamp}\",\"dId\":\"\",\"vName\":\"\"}}";
        Uri uri = new(url);
        string secret = $"{uri.AbsolutePath}{uri.Query.TrimStart('?')}{timestamp}{headerJson}";
        byte[] hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(credential.Token), Encoding.UTF8.GetBytes(secret));
        string sign = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(Convert.ToHexString(hash).ToLowerInvariant()))).ToLowerInvariant();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", SklandUserAgent);
        request.Headers.TryAddWithoutValidation("cred", credential.Cred);
        request.Headers.TryAddWithoutValidation("sign", sign);
        request.Headers.TryAddWithoutValidation("timestamp", timestamp.ToString(CultureInfo.InvariantCulture));
        request.Headers.TryAddWithoutValidation("platform", "");
        request.Headers.TryAddWithoutValidation("dId", "");
        request.Headers.TryAddWithoutValidation("vName", "");
        request.Headers.TryAddWithoutValidation("sk-game-role", $"3_{roleId}_{serverId}");
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"森空岛接口请求失败（HTTP {(int)response.StatusCode}）。");
        }
        JsonDocument document = JsonDocument.Parse(body);
        if (document.RootElement.TryGetProperty("code", out JsonElement code) && GetInt32(document.RootElement, "code") != 0)
        {
            string message = GetString(document.RootElement, "message");
            document.Dispose();
            throw new InvalidOperationException($"森空岛接口返回错误：{message}");
        }
        return document;
    }


    private async Task<SklandCredential> GetSklandCredentialAsync(string loginToken, CancellationToken cancellationToken)
    {
        using var grantRequest = new HttpRequestMessage(HttpMethod.Post, SklandGrantApi);
        grantRequest.Headers.TryAddWithoutValidation("User-Agent", SklandUserAgent);
        grantRequest.Content = JsonContent.Create(new { token = loginToken, appCode = SklandAppCode, type = 0 });
        using JsonDocument grant = await SendJsonAsync(grantRequest, cancellationToken).ConfigureAwait(false);
        if (GetInt32(grant.RootElement, "status") != 0
            || !grant.RootElement.TryGetProperty("data", out JsonElement grantData)
            || !grantData.TryGetProperty("code", out JsonElement codeElement))
        {
            throw new InvalidOperationException("获取森空岛授权失败，请重新登录终末地账号。");
        }
        string code = codeElement.GetString() ?? "";
        using var credRequest = new HttpRequestMessage(HttpMethod.Post, SklandCredApi);
        credRequest.Headers.TryAddWithoutValidation("User-Agent", SklandUserAgent);
        credRequest.Content = JsonContent.Create(new { kind = 1, code });
        using JsonDocument cred = await SendJsonAsync(credRequest, cancellationToken).ConfigureAwait(false);
        if (GetInt32(cred.RootElement, "code") != 0
            || !cred.RootElement.TryGetProperty("data", out JsonElement credData))
        {
            throw new InvalidOperationException("获取森空岛凭证失败，请重新登录终末地账号。");
        }
        return new SklandCredential(
            GetString(credData, "cred"),
            GetString(credData, "token"),
            GetString(credData, "userId"));
    }


    private static string GetBindingAppCode(string gameBiz)
    {
        return gameBiz.StartsWith("arknights", StringComparison.OrdinalIgnoreCase) ? "arknights" : "endfield";
    }


    private async Task<JsonDocument> SendJsonAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"鹰角接口请求失败（HTTP {(int)response.StatusCode}）。");
        }
        return JsonDocument.Parse(body);
    }


    private static int GetInt32(JsonElement element, string name)
    {
        if (element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value))
        {
            if (value.ValueKind is JsonValueKind.Number && value.TryGetInt32(out int result))
            {
                return result;
            }
            if (value.ValueKind is JsonValueKind.String && int.TryParse(value.GetString(), out result))
            {
                return result;
            }
        }
        return 0;
    }


    private static string GetString(JsonElement element, string name, string defaultValue = "")
    {
        if (element.ValueKind is not JsonValueKind.Object || !element.TryGetProperty(name, out JsonElement value))
        {
            return defaultValue;
        }
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? defaultValue,
            JsonValueKind.Number => value.GetRawText(),
            _ => defaultValue,
        };
    }
}

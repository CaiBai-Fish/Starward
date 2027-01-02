using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Core.WutheringWaves;


/// <summary>
/// 库街区 H5 接口返回的鸣潮小组件数据（/gamer/widget/game3/refresh 与 getData）。
/// </summary>
public sealed class WutheringWavesWidgetData
{
    public string RoleId { get; set; } = "";

    public string RoleName { get; set; } = "";

    public string ServerId { get; set; } = "";

    public string ServerName { get; set; } = "";

    public long ServerTime { get; set; }

    public WutheringWavesWidgetItem? Energy { get; set; }

    public WutheringWavesWidgetItem? Liveness { get; set; }

    public WutheringWavesWidgetItem? StoreEnergy { get; set; }

    public List<WutheringWavesWidgetItem> BattlePass { get; set; } = [];

    public string RawJson { get; set; } = "";
}


public sealed class WutheringWavesWidgetItem
{
    public string Name { get; set; } = "";

    public string? Icon { get; set; }

    public int Current { get; set; }

    public int Total { get; set; }

    public long RefreshTimeStamp { get; set; }

    public long ExpireTimeStamp { get; set; }

    public string? Value { get; set; }
}


public sealed class WutheringWavesRoleInfo
{
    public long UserId { get; set; }

    public string RoleId { get; set; } = "";

    public string RoleName { get; set; } = "";

    public string ServerId { get; set; } = "";

    public string ServerName { get; set; } = "";

    public string GameLevel { get; set; } = "";

    public bool IsDefault { get; set; }

    public string? GameHeadUrl { get; set; }
}


public sealed class WutheringWavesMineInfo
{
    public long UserId { get; set; }

    public string UserName { get; set; } = "";
}


/// <summary>
/// 库街区接口异常。Code 为接口返回的 code，TokenExpired 表示需要重新填写网页版 Token。
/// </summary>
public sealed class WutheringWavesApiException : Exception
{
    public int Code { get; }

    public bool TokenExpired { get; }

    public WutheringWavesApiException(int code, string message, bool tokenExpired = false) : base(message)
    {
        Code = code;
        TokenExpired = tokenExpired;
    }
}


/// <summary>
/// 库街区（KuroBBS）鸣潮数据接口客户端。
/// 使用网页版库街区（H5）请求头与用户手动获取的 token；token 有效期较短，失效时抛出 <see cref="WutheringWavesApiException"/>。
/// </summary>
public sealed class WutheringWavesDailyNoteClient
{
    private const string BaseUrl = "https://api.kurobbs.com";

    private const string H5UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";

    private const string H5DevCode = "QZlE9fzPUlHON9FGUsfLfWwyM2dRKr6K";

    private const string H5DistinctId = "19dafdce461609-023472cbe40c9b-1e462c69-2073600-19dafdce462ebd";

    private readonly HttpClient _httpClient;


    public WutheringWavesDailyNoteClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }


    /// <summary>
    /// 校验库街区 Token 并返回账号信息（POST /user/mineV2）。
    /// </summary>
    public async Task<WutheringWavesMineInfo> ValidateTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        using JsonDocument document = await PostAsync("/user/mineV2", token, new Dictionary<string, string> { ["size"] = "10" }, cancellationToken).ConfigureAwait(false);
        JsonElement data = GetData(document.RootElement);
        JsonElement mine = GetObject(data, "mine");
        return new WutheringWavesMineInfo
        {
            UserId = GetLong(mine, "userId") ?? 0,
            UserName = GetString(mine, "userName") ?? "",
        };
    }


    /// <summary>
    /// 读取当前库街区账号绑定的鸣潮角色列表（POST /gamer/role/list，gameId=3）。
    /// </summary>
    public async Task<List<WutheringWavesRoleInfo>> GetRolesAsync(string token, CancellationToken cancellationToken = default)
    {
        using JsonDocument document = await PostAsync("/gamer/role/list", token, new Dictionary<string, string> { ["gameId"] = "3" }, cancellationToken).ConfigureAwait(false);
        JsonElement data = GetData(document.RootElement);
        JsonElement list = default;
        if (data.ValueKind == JsonValueKind.Array)
        {
            list = data;
        }
        else if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("roleList", out JsonElement roleList) && roleList.ValueKind == JsonValueKind.Array)
        {
            list = roleList;
        }
        List<WutheringWavesRoleInfo> roles = [];
        if (list.ValueKind != JsonValueKind.Array)
        {
            return roles;
        }
        foreach (JsonElement item in list.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }
            long? gameId = GetLong(item, "gameId");
            if (gameId is not null and not 3)
            {
                continue;
            }
            string roleId = GetString(item, "roleId") ?? "";
            string serverId = GetString(item, "serverId") ?? "";
            if (string.IsNullOrWhiteSpace(roleId) || string.IsNullOrWhiteSpace(serverId))
            {
                continue;
            }
            roles.Add(new WutheringWavesRoleInfo
            {
                UserId = GetLong(item, "userId") ?? 0,
                RoleId = roleId,
                RoleName = GetString(item, "roleName") ?? "",
                ServerId = serverId,
                ServerName = GetString(item, "serverName") ?? "",
                GameLevel = GetString(item, "gameLevel") ?? "",
                IsDefault = GetBool(item, "isDefault") ?? false,
                GameHeadUrl = GetString(item, "gameHeadUrl"),
            });
        }
        return roles;
    }


    /// <summary>
    /// 读取鸣潮小组件数据。refresh=true 使用 /gamer/widget/game3/refresh（实时），否则使用 getData（缓存）。
    /// </summary>
    public async Task<WutheringWavesWidgetData> GetWidgetAsync(string token, string roleId, string serverId, bool refresh = true, CancellationToken cancellationToken = default)
    {
        string path = refresh ? "/gamer/widget/game3/refresh" : "/gamer/widget/game3/getData";
        Dictionary<string, string> form = new()
        {
            ["gameId"] = "3",
            ["sizeType"] = "1",
            ["type"] = "2",
        };
        if (!string.IsNullOrWhiteSpace(roleId))
        {
            form["roleId"] = roleId;
        }
        if (!string.IsNullOrWhiteSpace(serverId))
        {
            form["serverId"] = serverId;
        }
        using JsonDocument document = await PostAsync(path, token, form, cancellationToken).ConfigureAwait(false);
        JsonElement data = GetData(document.RootElement);
        if (data.ValueKind == JsonValueKind.String)
        {
            // 某些库街区接口会把 data 再包一层 JSON 字符串。
            using JsonDocument inner = JsonDocument.Parse(data.GetString() ?? "{}");
            return ParseWidget(inner.RootElement);
        }
        return ParseWidget(data);
    }


    private static WutheringWavesWidgetData ParseWidget(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object)
        {
            throw new WutheringWavesApiException(6001, "接口未返回鸣潮小组件数据，请检查库街区数据展示开关或绑定的角色。");
        }
        WutheringWavesWidgetData result = new()
        {
            RawJson = data.GetRawText(),
            RoleId = GetString(data, "roleId") ?? "",
            RoleName = GetString(data, "roleName") ?? "",
            ServerId = GetString(data, "serverId") ?? "",
            ServerName = GetString(data, "serverName") ?? "",
            ServerTime = GetLong(data, "serverTime") ?? 0,
            Energy = ParseItem(GetObjectOrNull(data, "energyData")),
            Liveness = ParseItem(GetObjectOrNull(data, "livenessData")),
            StoreEnergy = ParseItem(GetObjectOrNull(data, "storeEnergyData")),
        };
        if (data.TryGetProperty("battlePassData", out JsonElement battlePass) && battlePass.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in battlePass.EnumerateArray())
            {
                WutheringWavesWidgetItem? parsed = ParseItem(item);
                if (parsed is not null)
                {
                    result.BattlePass.Add(parsed);
                }
            }
        }
        return result;
    }


    private static WutheringWavesWidgetItem? ParseItem(JsonElement? item)
    {
        if (item is null || item.Value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }
        JsonElement value = item.Value;
        return new WutheringWavesWidgetItem
        {
            Name = GetString(value, "name") ?? "",
            Icon = GetString(value, "img"),
            Current = GetInt(value, "cur") ?? 0,
            Total = GetInt(value, "total") ?? 0,
            RefreshTimeStamp = GetLong(value, "refreshTimeStamp") ?? 0,
            ExpireTimeStamp = GetLong(value, "expireTimeStamp") ?? 0,
            Value = GetString(value, "value"),
        };
    }


    private async Task<JsonDocument> PostAsync(string path, string token, Dictionary<string, string> form, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new WutheringWavesApiException(220, "缺少库街区 Token", tokenExpired: true);
        }
        using HttpRequestMessage request = new(HttpMethod.Post, BaseUrl + path);
        request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");
        request.Headers.TryAddWithoutValidation("Accept-Language", "zh-CN,zh;q=0.9,en-US;q=0.8,en;q=0.7");
        request.Headers.TryAddWithoutValidation("Origin", "https://www.kurobbs.com");
        request.Headers.TryAddWithoutValidation("Referer", "https://www.kurobbs.com/");
        request.Headers.TryAddWithoutValidation("User-Agent", H5UserAgent);
        request.Headers.TryAddWithoutValidation("source", "h5");
        request.Headers.TryAddWithoutValidation("version", "3.0.1");
        request.Headers.TryAddWithoutValidation("devCode", H5DevCode);
        request.Headers.TryAddWithoutValidation("distinct_id", H5DistinctId);
        request.Headers.TryAddWithoutValidation("token", token);
        request.Content = new FormUrlEncodedContent(form);
        using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        string text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            if ((int)response.StatusCode is 401 or 403)
            {
                throw new WutheringWavesApiException(220, $"HTTP {(int)response.StatusCode}", tokenExpired: true);
            }
            throw new WutheringWavesApiException(0, $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}");
        }
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            throw new WutheringWavesApiException(0, "库街区接口返回了无法解析的数据。");
        }
        try
        {
            JsonElement root = document.RootElement;
            int code = GetInt(root, "code") ?? 0;
            string message = GetString(root, "msg") ?? GetString(root, "message") ?? "";
            string lower = message.ToLowerInvariant();
            bool tokenExpired = code is 220 or 401 or 403 or 1003
                || lower.Contains("token") || lower.Contains("登录") || lower.Contains("凭证") || lower.Contains("过期");
            if (code != 200)
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    message = $"库街区接口返回错误（code={code}）";
                }
                throw new WutheringWavesApiException(code, message, tokenExpired);
            }
            return document;
        }
        catch
        {
            document.Dispose();
            throw;
        }
    }


    private static JsonElement GetData(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out JsonElement data))
        {
            return data;
        }
        return default;
    }


    private static JsonElement GetObject(JsonElement parent, string name)
    {
        return GetObjectOrNull(parent, name) ?? default;
    }


    private static JsonElement? GetObjectOrNull(JsonElement parent, string name)
    {
        if (parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Object)
        {
            return value;
        }
        return null;
    }


    private static string? GetString(JsonElement parent, string name)
    {
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out JsonElement value))
        {
            return null;
        }
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            _ => value.ToString(),
        };
    }


    private static int? GetInt(JsonElement parent, string name)
    {
        long? value = GetLong(parent, name);
        if (value is >= int.MinValue and <= int.MaxValue)
        {
            return (int)value.Value;
        }
        return null;
    }


    private static long? GetLong(JsonElement parent, string name)
    {
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out JsonElement value))
        {
            return null;
        }
        if (value.ValueKind == JsonValueKind.Number)
        {
            if (value.TryGetInt64(out long number))
            {
                return number;
            }
            if (value.TryGetDouble(out double d))
            {
                return (long)d;
            }
        }
        else if (value.ValueKind == JsonValueKind.String && long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
        {
            return parsed;
        }
        return null;
    }


    private static bool? GetBool(JsonElement parent, string name)
    {
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out JsonElement value))
        {
            return null;
        }
        if (value.ValueKind == JsonValueKind.True)
        {
            return true;
        }
        if (value.ValueKind == JsonValueKind.False)
        {
            return false;
        }
        if (value.ValueKind == JsonValueKind.String && bool.TryParse(value.GetString(), out bool parsed))
        {
            return parsed;
        }
        return null;
    }
}

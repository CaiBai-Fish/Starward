namespace Starward.Core.GameRecord.HYG;

/// <summary>
/// 星布谷地国服战绩客户端
/// </summary>
public class HyperionHYGClient : GameRecordClientBase, IHYGRecordClient
{

    /// <summary>
    /// 星球名片接口基地址
    /// </summary>
    private const string GameRecordBaseUrl = "https://api-takumi.mihoyo.com/event/game_record_hyg";


    public override string AppVersion => HyperionAppVersion;

    public override string DefaultUAContent => HyperionUAContent;

    public override ServerRegion ServerRegion => ServerRegion.miHoYo;



    public HyperionHYGClient(HttpClient? httpClient = null) : base(httpClient)
    {

    }



    protected override void AddDeviceHeaders(HttpRequestMessage request)
    {
        base.AddDeviceHeaders(request);
        AddHeader(request, x_rpc_lang, Language);
        AddHeader(request, x_rpc_language, Language);
        AddHeader(request, x_rpc_game_biz, "hyg_cn");
    }



    /// <summary>
    /// 获取游戏账号信息
    /// </summary>
    public async Task<List<GameRecordRole>> GetGameRolesAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cookie))
        {
            throw new ArgumentNullException(nameof(cookie));
        }
        string url = $"https://passport-api.mihoyo.com/binding/api/getUserGameRolesByCookieToken?game_biz={gameBiz}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(Cookie, cookie);
        request.Headers.Add(Referer, "https://act.mihoyo.com/");
        var data = await CommonSendAsync<GameRecordRoleWrapper>(request, cancellationToken).ConfigureAwait(false);
        if (data.List is not null)
        {
            foreach (var item in data.List)
            {
                item.Cookie = cookie;
                try
                {
                    item.HeadIcon = await GetGameRoleHeadIconAsync(item, cancellationToken).ConfigureAwait(false);
                }
                catch (miHoYoApiException) { }
            }
        }
        return data.List ?? [];
    }



    /// <summary>
    /// 获取游戏账号头像
    /// </summary>
    public async Task<string> GetGameRoleHeadIconAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        var info = await GetRoleBasicInfoAsync(role, cancellationToken).ConfigureAwait(false);
        return info.Avatar;
    }



    /// <summary>
    /// 获取星球名片角色信息
    /// </summary>
    public async Task<HYGRoleBasicInfo> GetRoleBasicInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        string url = $"{GameRecordBaseUrl}/api/hyg/role/basicInfo?uid={role.Uid}&region={role.Region}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(Cookie, role.Cookie);
        request.Headers.Add(Referer, "https://act.mihoyo.com/");
        request.Headers.Add(x_rpc_app_version, AppVersion);
        return await CommonSendAsync<HYGRoleBasicInfo>(request, cancellationToken).ConfigureAwait(false);
    }



}

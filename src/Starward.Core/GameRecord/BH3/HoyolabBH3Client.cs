using Starward.Core.GameRecord.BH3.DailyNote;
using static Starward.Core.Passport.DynamicSecret;

namespace Starward.Core.GameRecord.BH3;

public class HoyolabBH3Client : GameRecordClientBase, IGameRecordClient, IGameRecordBH3Client
{

    public override string AppVersion => HoyolabAppVersion;

    public override string DefaultUAContent => HoyolabUAContent;

    public override ServerRegion ServerRegion => ServerRegion.HoYoverse;


    public HoyolabBH3Client(HttpClient? httpClient = null) : base(httpClient)
    {

    }


    /// <summary>
    /// 获取游戏账号信息
    /// </summary>
    /// <param name="gameBiz"></param>
    /// <param name="cookie"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<List<GameRecordRole>> GetGameRolesAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cookie))
        {
            throw new ArgumentNullException(nameof(cookie));
        }
        string url = $"https://api-account-os.hoyolab.com/binding/api/getUserGameRolesByCookieToken?game_biz={gameBiz}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(Cookie, cookie);
        request.Headers.Add(X_Request_With, com_mihoyo_hoyolab);
        request.Headers.Add(Referer, "https://act.hoyolab.com");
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
    /// <param name="role"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<string> GetGameRoleHeadIconAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {

        string url = $"https://bbs-api-os.hoyolab.com/game_record/app/honkai3rd/api/index?server={role.Region}&role_id={role.Uid}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(Cookie, role.Cookie);
        request.Headers.Add(DS, CreateWebDS2(ServerRegion, url));
        request.Headers.Add(Referer, "https://act.hoyolab.com/");
        request.Headers.Add(x_rpc_app_version, AppVersion);
        request.Headers.Add(x_rpc_client_type, "5");
        var data = await CommonSendAsync<GameRecordIndex>(request, cancellationToken).ConfigureAwait(false);
        return data.HeadIcon;
    }


    /// <summary>
    /// 崩坏3实时便笺
    /// </summary>
    /// <param name="role"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<BH3DailyNote> GetBH3DailyNoteAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        string url = $"https://bbs-api-os.hoyolab.com/game_record/app/honkai3rd/api/note?server={role.Region}&role_id={role.Uid}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(Cookie, role.Cookie);
        request.Headers.Add(DS, CreateWebDS2(ServerRegion, url));
        request.Headers.Add(Referer, "https://act.mihoyo.com/");
        request.Headers.Add(x_rpc_app_version, AppVersion);
        request.Headers.Add(x_rpc_client_type, "5");
        return await CommonSendAsync<BH3DailyNote>(request, cancellationToken).ConfigureAwait(false);
    }


    private async Task<T> GetBH3RecordAsync<T>(GameRecordRole role, string endpoint, CancellationToken cancellationToken) where T : class
    {
        string url = $"https://bbs-api-os.hoyolab.com/game_record/app/honkai3rd/api/{endpoint}?role_id={role.Uid}&server={role.Region}";
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(Cookie, role.Cookie);
        request.Headers.Add(DS, CreateWebDS2(ServerRegion, url));
        request.Headers.Add(Referer, "https://act.hoyolab.com/");
        request.Headers.Add(x_rpc_app_version, AppVersion);
        request.Headers.Add(x_rpc_client_type, "5");
        request.Headers.Add(X_Request_With, com_mihoyo_hoyolab);
        return await CommonSendAsync<T>(request, cancellationToken).ConfigureAwait(false);
    }


    /// <summary>
    /// 崩坏3超弦空间战绩
    /// </summary>
    public Task<BH3NewAbyssInfo> GetBH3NewAbyssInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default)
        => GetBH3RecordAsync<BH3NewAbyssInfo>(role, "newAbyssReport", cancellationToken);


    /// <summary>
    /// 崩坏3记忆战场战绩
    /// </summary>
    public Task<BH3BattleFieldInfo> GetBH3BattleFieldInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default)
        => GetBH3RecordAsync<BH3BattleFieldInfo>(role, "battleFieldReport", cancellationToken);


    /// <summary>
    /// 崩坏3往世乐土战绩
    /// </summary>
    public Task<BH3GodWarInfo> GetBH3GodWarInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default)
        => GetBH3RecordAsync<BH3GodWarInfo>(role, "godWar", cancellationToken);

}
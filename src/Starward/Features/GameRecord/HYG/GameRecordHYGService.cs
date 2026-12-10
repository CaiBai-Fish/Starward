using Microsoft.Extensions.DependencyInjection;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.HYG;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using ZiggyCreatures.Caching.Fusion;

namespace Starward.Features.GameRecord.HYG;

internal class GameRecordHYGService : GameRecordServiceBase
{

    private readonly HyperionHYGClient _hyperionHYGClient;


    public GameRecordHYGService(IServiceProvider serviceProvider) : base(serviceProvider)
    {
        _hyperionHYGClient = serviceProvider.GetRequiredService<HyperionHYGClient>();
    }



    private async Task<HyperionHYGClient> GetClientAsync(GameBiz gameBiz, CancellationToken cancellation = default)
    {
        ServerRegion region = GameBizToServerRegion(gameBiz);
        if (region is not ServerRegion.miHoYo)
        {
            throw new NotSupportedException($"GameBiz '{gameBiz}' is not supported.");
        }
        _hyperionHYGClient.DeviceInfo = await GetDeviceInfoAsync(region, cancellation);
        _hyperionHYGClient.Language = CultureInfo.CurrentUICulture.Name;
        return _hyperionHYGClient;
    }



    /// <summary>
    /// 获取游戏账号信息
    /// </summary>
    public async Task<List<GameRecordRole>> GetGameRolesAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(gameBiz, cancellationToken);
        return await client.GetGameRolesAsync(gameBiz, cookie, cancellationToken).ConfigureAwait(false);
    }



    /// <summary>
    /// 获取游戏账号头像
    /// </summary>
    public async Task<string> GetGameRoleHeadIconAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(role.GameBiz, cancellationToken);
        return await client.GetGameRoleHeadIconAsync(role, cancellationToken).ConfigureAwait(false);
    }



}

using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.GameRecord;
using Starward.Core.GameRecord.BH3;
using Starward.Core.GameRecord.BH3.DailyNote;
using Starward.Features.Database;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.BH3;

internal class GameRecordBH3Service : GameRecordServiceBase
{


    private readonly ILogger<GameRecordBH3Service> _logger;

    private readonly HyperionBH3Client _hyperionBH3Client;

    private readonly HoyolabBH3Client _hoyolabBH3Client;



    public GameRecordBH3Service(IServiceProvider serviceProvider) : base(serviceProvider)
    {
        _logger = serviceProvider.GetRequiredService<ILogger<GameRecordBH3Service>>();
        _hyperionBH3Client = serviceProvider.GetRequiredService<HyperionBH3Client>();
        _hoyolabBH3Client = serviceProvider.GetRequiredService<HoyolabBH3Client>();
    }



    private async Task<IGameRecordBH3Client> GetClientAsync(GameBiz gameBiz, CancellationToken cancellation = default)
    {
        ServerRegion region = GameBizToServerRegion(gameBiz);
        IGameRecordBH3Client client = region switch
        {
            ServerRegion.miHoYo => _hyperionBH3Client,
            ServerRegion.HoYoverse => _hoyolabBH3Client,
            _ => throw new NotSupportedException($"ServerRegion '{region}' is not supported.")
        };
        client.DeviceInfo = await GetDeviceInfoAsync(region, cancellation);
        client.Language = CultureInfo.CurrentUICulture.Name;
        return client;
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
        var client = await GetClientAsync(gameBiz, cancellationToken);
        return await client.GetGameRolesAsync(gameBiz, cookie, cancellationToken);
    }


    /// <summary>
    /// 获取游戏账号头像
    /// </summary>
    /// <param name="role"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<string> GetGameRoleHeadIconAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(role.GameBiz, cancellationToken);
        return await client.GetGameRoleHeadIconAsync(role, cancellationToken);
    }


    /// <summary>
    /// BH3 实时便笺
    /// </summary>
    /// <param name="role"></param>
    /// <param name="forceUpdate"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<BH3DailyNote> GetBH3DailyNoteAsync(GameRecordRole role, bool forceUpdate = false, CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(role.GameBiz, cancellationToken);
        string key = $"{nameof(BH3DailyNote)}_{role.Region}_{role.Uid}";
        if (forceUpdate || !_cache.TryGetValue(key, out BH3DailyNote? note))
        {
            note = await client.GetBH3DailyNoteAsync(role, cancellationToken);
            _cache.Set(key, note, TimeSpan.FromMinutes(1));
        }
        return note!;
    }



    /// <summary>
    /// 崩坏3超弦空间战绩（请求接口并写入本地缓存）
    /// </summary>
    public async Task<BH3NewAbyssInfo> RefreshBH3NewAbyssInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(role.GameBiz, cancellationToken);
        BH3NewAbyssInfo info = await client.GetBH3NewAbyssInfoAsync(role, cancellationToken);
        SaveBH3RecordCache("BH3NewAbyssInfo", role.Uid, info);
        return info;
    }


    /// <summary>
    /// 崩坏3超弦空间战绩（本地缓存）
    /// </summary>
    public BH3NewAbyssInfo? GetBH3NewAbyssInfo(GameRecordRole role)
    {
        return LoadBH3RecordCache<BH3NewAbyssInfo>("BH3NewAbyssInfo", role.Uid);
    }


    /// <summary>
    /// 崩坏3记忆战场战绩（请求接口并写入本地缓存）
    /// </summary>
    public async Task<BH3BattleFieldInfo> RefreshBH3BattleFieldInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(role.GameBiz, cancellationToken);
        BH3BattleFieldInfo info = await client.GetBH3BattleFieldInfoAsync(role, cancellationToken);
        SaveBH3RecordCache("BH3BattleFieldInfo", role.Uid, info);
        return info;
    }


    /// <summary>
    /// 崩坏3记忆战场战绩（本地缓存）
    /// </summary>
    public BH3BattleFieldInfo? GetBH3BattleFieldInfo(GameRecordRole role)
    {
        return LoadBH3RecordCache<BH3BattleFieldInfo>("BH3BattleFieldInfo", role.Uid);
    }


    /// <summary>
    /// 崩坏3往世乐土战绩（请求接口并写入本地缓存）
    /// </summary>
    public async Task<BH3GodWarInfo> RefreshBH3GodWarInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default)
    {
        var client = await GetClientAsync(role.GameBiz, cancellationToken);
        BH3GodWarInfo info = await client.GetBH3GodWarInfoAsync(role, cancellationToken);
        SaveBH3RecordCache("BH3GodWarInfo", role.Uid, info);
        return info;
    }


    /// <summary>
    /// 崩坏3往世乐土战绩（本地缓存）
    /// </summary>
    public BH3GodWarInfo? GetBH3GodWarInfo(GameRecordRole role)
    {
        return LoadBH3RecordCache<BH3GodWarInfo>("BH3GodWarInfo", role.Uid);
    }


    /// <summary>
    /// 写入崩坏3新战绩的本地缓存。
    /// </summary>
    private static void SaveBH3RecordCache(string table, long uid, object info)
    {
        string value = JsonSerializer.Serialize(info, AppConfig.JsonSerializerOptions);
        using var dapper = DatabaseService.CreateConnection();
        dapper.Execute($"""
            INSERT OR REPLACE INTO {table} (Uid, Value) VALUES (@Uid, @Value);
            """, new { Uid = uid, Value = value });
    }


    /// <summary>
    /// 读取崩坏3新战绩的本地缓存。
    /// </summary>
    private static T? LoadBH3RecordCache<T>(string table, long uid) where T : class
    {
        using var dapper = DatabaseService.CreateConnection();
        string? value = dapper.QueryFirstOrDefault<string>($"""
            SELECT Value FROM {table} WHERE Uid = @Uid LIMIT 1;
            """, new { Uid = uid });
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return JsonSerializer.Deserialize<T>(value, AppConfig.JsonSerializerOptions);
    }

}

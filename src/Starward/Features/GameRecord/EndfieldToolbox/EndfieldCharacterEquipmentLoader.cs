using Microsoft.Extensions.Logging;
using Starward.Features.Gacha.Endfield;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.EndfieldToolbox;


/// <summary>
/// 为终末地战绩中的干员补齐武器、四件装备与潜能信息。
/// 战绩接口的 chars 只含头像、等级等基础数据，需要按 charId 读取干员详情。
/// </summary>
internal static class EndfieldCharacterEquipmentLoader
{
    private const int MaxDegreeOfParallelism = 4;

    private const int MaxAttempts = 3;

    private static readonly ConcurrentDictionary<string, EndfieldCharView> Cache = new();


    public static async Task ApplyAsync(EndfieldRecordService recordService, ILogger logger,
        EndfieldGachaAccount account, IEnumerable<EndfieldCharView> characters, CancellationToken cancellationToken, bool fromCache = false)
    {
        try
        {
            List<IGrouping<string, EndfieldCharView>> groups = characters
                .Where(x => !string.IsNullOrWhiteSpace(x.CharId))
                .GroupBy(x => x.CharId)
                .ToList();
            if (groups.Count == 0)
            {
                return;
            }

            using SemaphoreSlim semaphore = new(MaxDegreeOfParallelism);
            List<Task> tasks = [];
            foreach (IGrouping<string, EndfieldCharView> group in groups)
            {
                string cacheKey = $"{account.AccountKey}:{group.Key}";
                if (Cache.TryGetValue(cacheKey, out EndfieldCharView? cached))
                {
                    foreach (EndfieldCharView character in group)
                    {
                        ApplyEquipment(character, cached);
                    }
                    continue;
                }
                tasks.Add(LoadAsync(recordService, logger, account, group.Key, cacheKey, group.ToList(), semaphore, cancellationToken, fromCache));
            }
            await Task.WhenAll(tasks);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning("Endfield character equipment failed: {Message}", ex.Message);
        }
    }


    private static async Task LoadAsync(EndfieldRecordService recordService, ILogger logger, EndfieldGachaAccount account,
        string charId, string cacheKey, List<EndfieldCharView> targets, SemaphoreSlim semaphore, CancellationToken cancellationToken, bool fromCache)
    {
        try
        {
            await semaphore.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        try
        {
            if (fromCache)
            {
                try
                {
                    using JsonDocument? document = recordService.GetCachedCharacterDetail(account, charId, "charId");
                    if (document is null)
                    {
                        return;
                    }
                    EndfieldCharView? cachedDetail = EndfieldRecordParser.ParseCharacterEquipment(document.RootElement);
                    if (cachedDetail is null)
                    {
                        return;
                    }
                    Cache[cacheKey] = cachedDetail;
                    foreach (EndfieldCharView target in targets)
                    {
                        ApplyEquipment(target, cachedDetail);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Read cached Endfield character {CharId} equipment failed", charId);
                }
                return;
            }
            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    using JsonDocument document = await recordService.GetCharacterDetailAsync(account, charId, "charId", cancellationToken);
                    EndfieldCharView? detail = EndfieldRecordParser.ParseCharacterEquipment(document.RootElement);
                    if (detail is null)
                    {
                        logger.LogWarning("Endfield character {CharId} equipment detail is empty", charId);
                        return;
                    }
                    Cache[cacheKey] = detail;
                    foreach (EndfieldCharView target in targets)
                    {
                        ApplyEquipment(target, detail);
                    }
                    return;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    if (attempt >= MaxAttempts)
                    {
                        logger.LogWarning("Endfield character {CharId} equipment failed after {Attempts} attempts: {Message}", charId, attempt, ex.Message);
                    }
                    else
                    {
                        await Task.Delay(300 * attempt, cancellationToken);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            semaphore.Release();
        }
    }


    private static void ApplyEquipment(EndfieldCharView target, EndfieldCharView source)
    {
        if (!string.IsNullOrWhiteSpace(source.AvatarUrl))
        {
            // 详情接口的 avatarRtUrl 是竖向角色头像，替换列表里的方形 avatarUrl。
            target.AvatarUrl = source.AvatarUrl;
        }
        target.WeaponName = source.WeaponName;
        target.WeaponIcon = source.WeaponIcon;
        target.WeaponLevelText = source.WeaponLevelText;
        target.EquipSlots = source.EquipSlots;
        if (source.PotentialLevel > 0)
        {
            target.PotentialLevel = source.PotentialLevel;
            target.PotentialText = $"命座 {source.PotentialLevel}";
        }
        if (!string.IsNullOrWhiteSpace(source.PotentialIconUrl))
        {
            target.PotentialIconUrl = source.PotentialIconUrl;
        }
        target.NotifyEquipmentChanged();
    }
}

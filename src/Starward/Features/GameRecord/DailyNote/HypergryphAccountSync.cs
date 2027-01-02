using Microsoft.Extensions.Logging;
using Starward.Features.Gacha.Endfield;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.DailyNote;

/// <summary>
/// 鹰角通行证账号在各模块间的统一同步入口。
/// 同一个 loginToken 同时适用于明日方舟与终末地，登录后应写入体力便笺、明日方舟记录、终末地工具箱/抽卡三处存储，
/// 避免在某个入口登录后，其他游戏的体力与账号信息仍无法复用或刷新。
/// </summary>
public static class HypergryphAccountSync
{
    private static readonly ILogger Logger = AppConfig.GetService<ILoggerFactory>().CreateLogger("HypergryphAccountSync");


    /// <summary>
    /// 从包含 loginToken 的森空岛 Cookie 中提取通行证并同步到所有模块。
    /// </summary>
    public static Task<List<EndfieldGachaAccount>> SyncFromCookieAsync(string cookie, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cookie))
        {
            throw new ArgumentException("Cookie 不能为空。", nameof(cookie));
        }
        string loginToken = EndfieldGachaService.ExtractLoginToken(cookie);
        if (string.IsNullOrWhiteSpace(loginToken))
        {
            throw new InvalidOperationException("Cookie 中未找到 loginToken，请确认已登录森空岛网页版并复制完整 Cookie。");
        }
        return SyncFromLoginTokenAsync(loginToken, progress, cancellationToken);
    }


    /// <summary>
    /// 用一次登录得到的鹰角 passport loginToken 同步所有 Hypergryph 相关模块。
    /// 账号未绑定某个游戏时该模块会失败并被忽略；至少一个模块保存成功即视为登录成功。
    /// 返回同步得到的终末地账号列表（未绑定终末地时为空）。
    /// </summary>
    public static async Task<List<EndfieldGachaAccount>> SyncFromLoginTokenAsync(string loginToken, IProgress<string>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loginToken);
        loginToken = loginToken.Trim();
        List<EndfieldGachaAccount> endfieldAccounts = [];
        List<Exception> errors = [];
        bool saved = false;

        try
        {
            progress?.Report("正在读取明日方舟与终末地角色信息");
            await AppConfig.GetService<HypergryphDailyNoteService>().AddAccountAsync(loginToken, cancellationToken).ConfigureAwait(false);
            saved = true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            errors.Add(ex);
            Logger.LogWarning(ex, "Sync Hypergryph passport to daily note failed.");
        }

        try
        {
            progress?.Report("正在读取终末地角色");
            endfieldAccounts = await AppConfig.GetService<EndfieldGachaService>().AddAccountsFromLoginTokenAsync(loginToken, progress, cancellationToken).ConfigureAwait(false);
            saved = true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            errors.Add(ex);
            Logger.LogWarning(ex, "Sync Hypergryph passport to Endfield toolbox failed.");
        }

        try
        {
            progress?.Report("正在读取明日方舟角色");
            await AppConfig.GetService<ArknightsDailyNoteService>().AddAccountAsync(loginToken, cancellationToken).ConfigureAwait(false);
            saved = true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            errors.Add(ex);
            Logger.LogWarning(ex, "Sync Hypergryph passport to Arknights record failed.");
        }

        if (!saved && errors.Count > 0)
        {
            throw errors[0];
        }
        return endfieldAccounts;
    }
}

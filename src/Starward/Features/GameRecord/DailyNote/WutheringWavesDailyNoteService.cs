using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.WutheringWaves;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.DailyNote;


/// <summary>
/// 鸣潮体力卡片展示数据（来源：/gamer/widget/game3/refresh 与 /gamer/role/list）。
/// </summary>
public sealed class WutheringWavesDailyNote
{
    public string RoleName { get; set; } = "";

    public string ServerName { get; set; } = "";

    /// <summary>
    /// 联觉等级，来自 /gamer/role/list 的 gameLevel（widget 接口本身不返回等级）。
    /// </summary>
    public string Level { get; set; } = "";

    public string LevelText => string.IsNullOrWhiteSpace(Level) ? "--" : Level;

    /// <summary>
    /// 特征码，即角色列表中的 roleId。
    /// </summary>
    public string FeatureCode { get; set; } = "";

    public string FeatureCodeText => string.IsNullOrWhiteSpace(FeatureCode) ? "--" : FeatureCode;

    public int EnergyCurrent { get; set; }

    public int EnergyMax { get; set; }

    public string EnergyText => $"{EnergyCurrent}/{EnergyMax}";

    public string EnergyRecoveryText { get; set; } = "";

    public bool HasEnergyRecoveryText => !string.IsNullOrEmpty(EnergyRecoveryText);

    public string EnergyIcon { get; set; } = "";

    public int LivenessCurrent { get; set; }

    public int LivenessMax { get; set; }

    public string LivenessText => $"{LivenessCurrent}/{LivenessMax}";

    public string LivenessIcon { get; set; } = "";

    public int StoreEnergyCurrent { get; set; }

    public int StoreEnergyMax { get; set; }

    public string StoreEnergyText => $"{StoreEnergyCurrent}/{StoreEnergyMax}";

    public string StoreEnergyIcon { get; set; } = "";

    public int RadioLevel { get; set; }

    public bool HasRadioLevel { get; set; }

    public string RadioLevelText => HasRadioLevel ? $"等级.{RadioLevel}" : "等级.--";

    public int WeeklyExpCurrent { get; set; }

    public int WeeklyExpMax { get; set; }

    public bool HasWeeklyExp { get; set; }

    public string WeeklyExpText => HasWeeklyExp ? $"{WeeklyExpCurrent}/{WeeklyExpMax}" : "--/--";

    public string BattlePassIcon { get; set; } = "";

    public bool HasBattlePassIcon => !string.IsNullOrEmpty(BattlePassIcon);

    public bool HasNoBattlePassIcon => string.IsNullOrEmpty(BattlePassIcon);
}


/// <summary>
/// 已保存的库街区账号（Token 仅在内存中使用，落盘时用 Windows DPAPI 加密）。
/// </summary>
public sealed class WutheringWavesAccount
{
    public string Token { get; set; } = "";

    public long UserId { get; set; }

    public string UserName { get; set; } = "";

    public string RoleId { get; set; } = "";

    public string RoleName { get; set; } = "";

    public string ServerId { get; set; } = "";

    public string ServerName { get; set; } = "";

    public string GameLevel { get; set; } = "";
}


/// <summary>
/// 库街区 Token 存储与鸣潮体力查询。库街区没有开放第三方 OAuth，Token 需用户从网页版库街区手动获取，有效期通常为数小时到数天。
/// </summary>
public sealed class WutheringWavesDailyNoteService
{
    private readonly ILogger<WutheringWavesDailyNoteService> _logger = AppConfig.GetLogger<WutheringWavesDailyNoteService>();

    private readonly WutheringWavesDailyNoteClient _client;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };


    public WutheringWavesDailyNoteService(WutheringWavesDailyNoteClient client)
    {
        _client = client;
    }


    private static string AccountFilePath
    {
        get
        {
            string folder = AppConfig.UserDataFolder ?? AppContext.BaseDirectory;
            return Path.Combine(folder, "WutheringWavesAccount.json");
        }
    }


    public WutheringWavesAccount? GetAccount()
    {
        try
        {
            string path = AccountFilePath;
            if (!File.Exists(path))
            {
                return null;
            }
            StoredWutheringWavesAccount? stored = JsonSerializer.Deserialize<StoredWutheringWavesAccount>(File.ReadAllText(path), JsonOptions);
            if (stored is null || string.IsNullOrWhiteSpace(stored.ProtectedToken))
            {
                return null;
            }
            string token = EndfieldTokenProtector.Unprotect(Convert.FromBase64String(stored.ProtectedToken));
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }
            return new WutheringWavesAccount
            {
                Token = token,
                UserId = stored.UserId,
                UserName = stored.UserName,
                RoleId = stored.RoleId,
                RoleName = stored.RoleName,
                ServerId = stored.ServerId,
                ServerName = stored.ServerName,
                GameLevel = stored.GameLevel,
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Read saved Wuthering Waves account failed.");
            return null;
        }
    }


    /// <summary>
    /// 校验并保存库街区 Token，同时读取绑定的鸣潮角色（联觉等级、特征码、区服）。
    /// </summary>
    public async Task<WutheringWavesAccount> AddAccountAsync(string token, CancellationToken cancellationToken = default)
    {
        token = NormalizeToken(token);
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("请填写库街区 Token。");
        }
        WutheringWavesMineInfo mine = await _client.ValidateTokenAsync(token, cancellationToken).ConfigureAwait(false);
        List<WutheringWavesRoleInfo> roles = await _client.GetRolesAsync(token, cancellationToken).ConfigureAwait(false);
        if (roles.Count == 0)
        {
            throw new InvalidOperationException("该库街区账号未绑定鸣潮角色，请先在库街区 App 中绑定角色。");
        }
        WutheringWavesRoleInfo role = roles.FirstOrDefault(x => x.IsDefault) ?? roles[0];
        WutheringWavesAccount account = new()
        {
            Token = token,
            UserId = mine.UserId,
            UserName = mine.UserName,
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            ServerId = role.ServerId,
            ServerName = role.ServerName,
            GameLevel = role.GameLevel,
        };
        SaveAccount(account);
        _logger.LogInformation("Wuthering Waves account saved: roleId={RoleId}, serverId={ServerId}, level={Level}", account.RoleId, account.ServerId, account.GameLevel);
        return account;
    }


    public void RemoveAccount()
    {
        try
        {
            string path = AccountFilePath;
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Delete saved Wuthering Waves account failed.");
        }
    }


    /// <summary>
    /// 查询实时鸣潮体力数据（POST /gamer/widget/game3/refresh）。
    /// </summary>
    public async Task<WutheringWavesDailyNote> GetDailyNoteAsync(string gameBiz, bool forceUpdate = true, CancellationToken cancellationToken = default)
    {
        WutheringWavesAccount account = GetAccount() ?? throw new InvalidOperationException("请先登录库街区账号。");
        // refresh 返回实时数据（getData 为缓存），这里始终使用 refresh。
        WutheringWavesWidgetData data = await _client.GetWidgetAsync(account.Token, account.RoleId, account.ServerId, refresh: true, cancellationToken).ConfigureAwait(false);
        _logger.LogDebug("Wuthering Waves widget ({GameBiz}): {Json}", gameBiz, data.RawJson);

        WutheringWavesDailyNote note = new()
        {
            RoleName = string.IsNullOrWhiteSpace(data.RoleName) ? account.RoleName : data.RoleName,
            ServerName = string.IsNullOrWhiteSpace(data.ServerName) ? account.ServerName : data.ServerName,
            Level = account.GameLevel,
            FeatureCode = string.IsNullOrWhiteSpace(data.RoleId) ? account.RoleId : data.RoleId,
        };

        if (data.Energy is { } energy)
        {
            note.EnergyCurrent = energy.Current;
            note.EnergyMax = energy.Total;
            note.EnergyIcon = AllowedIconUrl(energy.Icon);
            if (energy.Current >= energy.Total && energy.Total > 0)
            {
                note.EnergyRecoveryText = "已回满";
            }
            else if (energy.RefreshTimeStamp > 0)
            {
                long now = data.ServerTime > 0 ? data.ServerTime : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                note.EnergyRecoveryText = FormatRecoveryTime(energy.RefreshTimeStamp - now);
            }
        }

        if (data.Liveness is { } liveness)
        {
            note.LivenessCurrent = liveness.Current;
            note.LivenessMax = liveness.Total;
            note.LivenessIcon = AllowedIconUrl(liveness.Icon);
        }

        if (data.StoreEnergy is { } storeEnergy)
        {
            note.StoreEnergyCurrent = storeEnergy.Current;
            note.StoreEnergyMax = storeEnergy.Total;
            note.StoreEnergyIcon = AllowedIconUrl(storeEnergy.Icon);
        }

        List<WutheringWavesWidgetItem> battlePass = data.BattlePass;
        WutheringWavesWidgetItem? radio = battlePass.FirstOrDefault(x => x.Name.Contains("电台") || x.Name.Contains("等级"));
        WutheringWavesWidgetItem? exp = battlePass.FirstOrDefault(x => x.Name.Contains("经验"));
        radio ??= battlePass.Count > 0 ? battlePass[0] : null;
        exp ??= battlePass.Count > 1 ? battlePass[1] : null;
        if (radio is not null)
        {
            note.RadioLevel = radio.Current;
            note.HasRadioLevel = true;
        }
        if (exp is not null)
        {
            note.WeeklyExpCurrent = exp.Current;
            note.WeeklyExpMax = exp.Total;
            note.HasWeeklyExp = true;
        }
        note.BattlePassIcon = AllowedIconUrl(radio?.Icon) ?? AllowedIconUrl(exp?.Icon) ?? "";
        return note;
    }


    private void SaveAccount(WutheringWavesAccount account)
    {
        string folder = AppConfig.UserDataFolder ?? AppContext.BaseDirectory;
        Directory.CreateDirectory(folder);
        string protectedToken = Convert.ToBase64String(EndfieldTokenProtector.Protect(account.Token));
        StoredWutheringWavesAccount stored = new()
        {
            ProtectedToken = protectedToken,
            UserId = account.UserId,
            UserName = account.UserName,
            RoleId = account.RoleId,
            RoleName = account.RoleName,
            ServerId = account.ServerId,
            ServerName = account.ServerName,
            GameLevel = account.GameLevel,
        };
        string path = AccountFilePath;
        string tempPath = path + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(stored, JsonOptions));
        File.Move(tempPath, path, overwrite: true);
    }


    private static string NormalizeToken(string? token)
    {
        token = token?.Trim().Trim('"', '\'');
        if (token is not null && token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            token = token[7..].Trim();
        }
        return token ?? "";
    }


    private static string AllowedIconUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "";
        }
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
            && uri.Scheme == Uri.UriSchemeHttps
            && (uri.Host.Equals("web-static.kurobbs.com", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".kurobbs.com", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".kurobbs.com.cn", StringComparison.OrdinalIgnoreCase)))
        {
            return url;
        }
        return "";
    }


    private static string FormatRecoveryTime(long seconds)
    {
        if (seconds <= 0)
        {
            return "即将回满";
        }
        TimeSpan time = TimeSpan.FromSeconds(seconds);
        int hours = (int)time.TotalHours;
        if (hours > 0)
        {
            return $"{hours}小时{time.Minutes}分钟";
        }
        if (time.Minutes > 0)
        {
            return $"{time.Minutes}分钟";
        }
        return $"{time.Seconds}秒";
    }


    private sealed class StoredWutheringWavesAccount
    {
        public string? ProtectedToken { get; set; }

        public long UserId { get; set; }

        public string UserName { get; set; } = "";

        public string RoleId { get; set; } = "";

        public string RoleName { get; set; } = "";

        public string ServerId { get; set; } = "";

        public string ServerName { get; set; } = "";

        public string GameLevel { get; set; } = "";
    }
}

using Microsoft.Extensions.Logging;
using Starward.Core;
using Starward.Core.Hypergryph;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Starward.Features.GameRecord.DailyNote;


/// <summary>
/// 鹰角游戏（明日方舟 / 终末地）的体力与账号数据。
/// 统一模型同时覆盖两个游戏的看板字段，界面按游戏显示。
/// </summary>
public sealed class HypergryphDailyNote
{
    public bool IsArknights { get; set; }

    public bool IsEndfield { get; set; }

    public string RoleName { get; set; } = "";

    public string Uid { get; set; } = "";

    public string ServerName { get; set; } = "";

    public int Level { get; set; }

    public int CurrentAp { get; set; }

    public int MaxAp { get; set; }

    public string ApText => $"{CurrentAp}/{MaxAp}";

    /// <summary>
    /// 体力恢复提示，例如「已满」或「1:23:45 后恢复」。
    /// </summary>
    public string RecoverText { get; set; } = "";

    public TimeSpan RecoverTime { get; set; }

    public int RecoverHours => (int)RecoverTime.TotalHours;

    public int RecoverMinutes => RecoverTime.Minutes;

    public int DailyCurrent { get; set; }

    public int DailyMax { get; set; }

    public string DailyText => $"{DailyCurrent}/{DailyMax}";

    public int WeeklyCurrent { get; set; }

    public int WeeklyMax { get; set; }

    public string WeeklyText => $"{WeeklyCurrent}/{WeeklyMax}";

    public int RecruitCurrent { get; set; }

    public int RecruitMax { get; set; }

    public string RecruitText => $"{RecruitCurrent}/{RecruitMax}";

    public int CampaignCurrent { get; set; }

    public int CampaignMax { get; set; }

    public string CampaignText => $"{CampaignCurrent}/{CampaignMax}";

    public string MainStage { get; set; } = "";

    public string TrainingText { get; set; } = "";

    public string TrainingCharName { get; set; } = "";

    public TimeSpan TrainingRemain { get; set; }

    public bool HasTraining => TrainingRemain > TimeSpan.Zero;

    public int BattlePassLevel { get; set; }

    public int MaxBattlePassLevel { get; set; }

    public int MaxLevel { get; set; }

    public bool HasCredit => CreditMax > 0;

    public int Credit { get; set; }

    public int CreditMax { get; set; }

    /// <summary>终末地看板中「理智」的别名。</summary>
    public int CurrentSanity => CurrentAp;

    /// <summary>终末地看板中「理智上限」的别名。</summary>
    public int MaxSanity => MaxAp;

    /// <summary>终末地看板中「活跃度」的别名。</summary>
    public int DailyActivity => DailyCurrent;

    /// <summary>终末地看板中「活跃度上限」的别名。</summary>
    public int DailyActivityMax => DailyMax;

    /// <summary>终末地看板中「每周事务」的别名。</summary>
    public int WeeklyTask => WeeklyCurrent;

    /// <summary>终末地看板中「每周事务上限」的别名。</summary>
    public int WeeklyTaskMax => WeeklyMax;
}


/// <summary>
/// 鹰角账号存储与看板查询。
/// </summary>
public sealed class HypergryphDailyNoteService
{
    private readonly ILogger<HypergryphDailyNoteService> _logger = AppConfig.GetLogger<HypergryphDailyNoteService>();

    private readonly HypergryphAccountClient _client = new();

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };


    private static string AccountFilePath
    {
        get
        {
            string folder = AppConfig.UserDataFolder ?? AppContext.BaseDirectory;
            return Path.Combine(folder, "HypergryphAccount.json");
        }
    }


    public HypergryphAccount? GetAccount(string gameBiz)
    {
        List<HypergryphAccount> accounts = GetAccounts();
        return accounts.FirstOrDefault(x => x.GameBiz == gameBiz && x.Uid == GetCurrentUid())
               ?? accounts.FirstOrDefault(x => x.GameBiz == gameBiz);
    }


    public List<HypergryphAccount> GetAccounts()
    {
        List<HypergryphAccount> accounts = [];
        try
        {
            StoredAccounts stored = ReadStoredAccounts();
            foreach (StoredAccount item in stored.Accounts)
            {
                if (string.IsNullOrWhiteSpace(item.Uid) || string.IsNullOrWhiteSpace(item.LoginToken))
                {
                    continue;
                }
                try
                {
                    string token = EndfieldTokenProtector.Unprotect(Convert.FromBase64String(item.LoginToken));
                    accounts.Add(new HypergryphAccount
                    {
                        GameBiz = item.GameBiz,
                        Uid = item.Uid,
                        NickName = item.NickName,
                        ServerName = item.ServerName,
                        LoginToken = token,
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Decrypt saved Hypergryph account {Uid} failed.", item.Uid);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Read saved Hypergryph accounts failed.");
        }
        return accounts;
    }


    private string GetCurrentUid()
    {
        try
        {
            return ReadStoredAccounts().CurrentUid;
        }
        catch
        {
            return "";
        }
    }


    public void RemoveAccount(string gameBiz)
    {
        StoredAccounts stored = ReadStoredAccounts();
        int removed = stored.Accounts.RemoveAll(x => x.GameBiz == gameBiz);
        if (removed > 0)
        {
            WriteStoredAccounts(stored);
        }
    }


    /// <summary>
    /// 用鹰角登录 token 添加账号：换取 OAuth 凭证、同时查询明日方舟与终末地的绑定角色并保存。
    /// 鹰角通行证是账号级的，同一个 token 对两个游戏通用，因此一次登录即可覆盖两个游戏。
    /// </summary>
    public async Task<List<HypergryphAccount>> AddAccountAsync(string loginToken, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(loginToken);
        string protectedToken = Convert.ToBase64String(EndfieldTokenProtector.Protect(loginToken));
        StoredAccounts stored = ReadStoredAccounts();
        List<HypergryphAccount> added = [];
        foreach (string gameBiz in new[] { "arknights_cn", "endfield_cn" })
        {
            HypergryphBindingAccount? binding;
            try
            {
                binding = await _client.GetBindingAccountAsync(gameBiz, loginToken, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Query Hypergryph binding failed ({GameBiz}).", gameBiz);
                continue;
            }
            if (binding is null)
            {
                continue;
            }
            StoredAccount? existing = stored.Accounts.FirstOrDefault(x => x.GameBiz == gameBiz);
            if (existing is null)
            {
                stored.Accounts.Add(new StoredAccount
                {
                    GameBiz = gameBiz,
                    Uid = binding.Uid,
                    NickName = binding.NickName,
                    ServerName = binding.ServerName,
                    LoginToken = protectedToken,
                });
            }
            else
            {
                existing.Uid = binding.Uid;
                existing.NickName = binding.NickName;
                existing.ServerName = binding.ServerName;
                existing.LoginToken = protectedToken;
            }
            added.Add(new HypergryphAccount
            {
                GameBiz = gameBiz,
                Uid = binding.Uid,
                NickName = binding.NickName,
                ServerName = binding.ServerName,
                LoginToken = loginToken,
            });
        }
        if (added.Count == 0)
        {
            throw new InvalidOperationException("该鹰角账号未绑定明日方舟或终末地角色。");
        }
        stored.CurrentUid = added[0].Uid;
        WriteStoredAccounts(stored);
        return added;
    }


    /// <summary>
    /// 读取游戏看板（体力、日常、训练等）。
    /// </summary>
    public async Task<HypergryphDailyNote> GetDailyNoteAsync(string gameBiz, bool forceUpdate = false, CancellationToken cancellationToken = default)
    {
        HypergryphAccount? account = GetAccount(gameBiz);
        if (account is null)
        {
            // 通行证 token 对两个游戏通用：若已登录过任一游戏，自动用该 token 补绑当前游戏，避免重复登录。
            HypergryphAccount? existing = GetAccounts().FirstOrDefault();
            if (existing is not null)
            {
                try
                {
                    List<HypergryphAccount> bound = await AddAccountAsync(existing.LoginToken, cancellationToken).ConfigureAwait(false);
                    account = bound.FirstOrDefault(x => x.GameBiz == gameBiz);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Auto bind Hypergryph game failed ({GameBiz}).", gameBiz);
                }
            }
        }
        if (account is null)
        {
            throw new InvalidOperationException("请先登录鹰角账号。");
        }
        using JsonDocument document = await _client.GetKanbanAsync(gameBiz, account.LoginToken, account.Uid, cancellationToken).ConfigureAwait(false);
        JsonElement root = document.RootElement;
        bool isArknights = gameBiz.StartsWith("arknights", StringComparison.OrdinalIgnoreCase);
        string kanbanName = isArknights ? "ark_kanban" : "beyond_kanban";
        if (!root.TryGetProperty(kanbanName, out JsonElement kanban) || kanban.ValueKind is not JsonValueKind.Object)
        {
            string bizCode = root.TryGetProperty("biz_code", out JsonElement code) ? code.ToString() : "";
            throw new InvalidOperationException($"官方接口未返回游戏看板数据（{bizCode}），请重新登录鹰角账号。");
        }
        _logger.LogInformation("Hypergryph kanban ({GameBiz}): {Json}", gameBiz, kanban.GetRawText());

        var note = new HypergryphDailyNote
        {
            IsArknights = isArknights,
            IsEndfield = !isArknights,
            RoleName = GetString(kanban, "nickname", account.NickName),
            Uid = GetString(kanban, "uid", account.Uid),
            ServerName = account.ServerName,
        };
        if (isArknights)
        {
            ParseArknights(kanban, note);
        }
        else
        {
            ParseEndfield(kanban, note);
            try
            {
                string serverId = HypergryphGameConstants.GetProfile(gameBiz).SubChannel;
                using JsonDocument detail = await _client.GetEndfieldCardDetailAsync(account.LoginToken, note.Uid, serverId, cancellationToken).ConfigureAwait(false);
                ApplyEndfieldCredit(note, detail.RootElement);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Read Endfield credit failed.");
            }
        }
        return note;
    }


    /// <summary>
    /// 从森空岛 card/detail 接口读取终末地信用（count/total）。
    /// </summary>
    private static void ApplyEndfieldCredit(HypergryphDailyNote note, JsonElement root)
    {
        if (!root.TryGetProperty("data", out JsonElement data) || data.ValueKind is not JsonValueKind.Object)
        {
            return;
        }
        JsonElement credit = default;
        if (data.TryGetProperty("credit", out JsonElement direct) && direct.ValueKind is JsonValueKind.Object)
        {
            credit = direct;
        }
        else if (data.TryGetProperty("detail", out JsonElement detail) && detail.ValueKind is JsonValueKind.Object
                 && detail.TryGetProperty("credit", out JsonElement nested) && nested.ValueKind is JsonValueKind.Object)
        {
            credit = nested;
        }
        if (credit.ValueKind is not JsonValueKind.Object)
        {
            return;
        }
        note.Credit = GetInt32(credit, "count") is 0 ? GetInt32(credit, "current") : GetInt32(credit, "count");
        note.CreditMax = GetInt32(credit, "total") is 0 ? GetInt32(credit, "max") : GetInt32(credit, "total");
    }


    private static void ParseArknights(JsonElement kanban, HypergryphDailyNote note)
    {
        JsonElement ap = GetObject(kanban, "ap");
        JsonElement taskInfo = GetObject(kanban, "task_info");
        JsonElement daily = GetObject(taskInfo, "daily");
        JsonElement weekly = GetObject(taskInfo, "weekly");
        JsonElement extend = GetObject(kanban, "extend_game_play_info");
        JsonElement recruit = GetObject(extend, "recruit");
        JsonElement campaign = GetObject(extend, "campaign_info");
        JsonElement building = GetObject(kanban, "building");
        JsonElement training = GetObject(building, "training");

        note.Level = GetInt32(kanban, "level");
        note.CurrentAp = GetInt32(ap, "current");
        note.MaxAp = GetInt32(ap, "max");
        note.DailyCurrent = GetInt32(daily, "current");
        note.DailyMax = GetInt32(daily, "max");
        note.WeeklyCurrent = GetInt32(weekly, "current");
        note.WeeklyMax = GetInt32(weekly, "max");
        note.RecruitCurrent = GetInt32(recruit, "current");
        note.RecruitMax = GetInt32(recruit, "max");
        note.CampaignCurrent = GetInt32(campaign, "current");
        note.CampaignMax = GetInt32(campaign, "max");
        note.MainStage = GetString(extend, "main_stage_progress");
        long fullTimestamp = GetLong(ap, "complete_recovery_time");
        note.RecoverTime = fullTimestamp > 0
            ? DateTimeOffset.FromUnixTimeSeconds(fullTimestamp) - DateTimeOffset.Now
            : TimeSpan.Zero;
        if (note.RecoverTime < TimeSpan.Zero)
        {
            note.RecoverTime = TimeSpan.Zero;
        }
        note.RecoverText = FormatRecovery(fullTimestamp, note.CurrentAp, note.MaxAp);

        string trainingName = GetString(training, "char_name");
        long trainingSeconds = GetLong(training, "remain_secs");
        if (!string.IsNullOrWhiteSpace(trainingName) && trainingSeconds > 0)
        {
            note.TrainingCharName = trainingName;
            note.TrainingRemain = TimeSpan.FromSeconds(trainingSeconds);
            note.TrainingText = $"{trainingName}（{FormatTimeSpan(note.TrainingRemain)}）";
        }
    }


    private static void ParseEndfield(JsonElement kanban, HypergryphDailyNote note)
    {
        JsonElement ap = GetObject(kanban, "ap");
        JsonElement sanity = GetObject(kanban, "sanity");
        JsonElement level = GetObject(kanban, "level");
        JsonElement battlePass = GetObject(kanban, "bp_level");
        JsonElement dailyTask = GetObject(kanban, "daily_task_info");
        JsonElement weeklyTask = GetObject(kanban, "weekly_task_info");

        note.Level = GetInt32(level, "cur") is 0 ? GetInt32(level, "current") : GetInt32(level, "cur");
        note.CurrentAp = GetInt32(ap, "current") is 0 ? GetInt32(sanity, "current") : GetInt32(ap, "current");
        note.MaxAp = GetInt32(ap, "max") is 0 ? GetInt32(sanity, "max") : GetInt32(ap, "max");
        note.BattlePassLevel = GetInt32(battlePass, "cur") is 0 ? GetInt32(battlePass, "current") : GetInt32(battlePass, "cur");
        note.MaxBattlePassLevel = GetInt32(battlePass, "max_level") is 0 ? GetInt32(battlePass, "max") : GetInt32(battlePass, "max_level");
        note.DailyCurrent = GetInt32(dailyTask, "activity") is 0 ? GetInt32(dailyTask, "current") : GetInt32(dailyTask, "activity");
        note.DailyMax = GetInt32(dailyTask, "complete_count") is 0 ? GetInt32(dailyTask, "max") : GetInt32(dailyTask, "complete_count");
        note.WeeklyCurrent = GetInt32(weeklyTask, "cur") is 0 ? GetInt32(weeklyTask, "current") : GetInt32(weeklyTask, "cur");
        note.WeeklyMax = GetInt32(weeklyTask, "max");
        note.MaxLevel = GetInt32(level, "max_level") is 0 ? GetInt32(level, "max") : GetInt32(level, "max_level");
        long fullTimestamp = GetLong(ap, "complete_recovery_time");
        note.RecoverTime = fullTimestamp > 0
            ? DateTimeOffset.FromUnixTimeSeconds(fullTimestamp) - DateTimeOffset.Now
            : TimeSpan.Zero;
        if (note.RecoverTime < TimeSpan.Zero)
        {
            note.RecoverTime = TimeSpan.Zero;
        }
        note.RecoverText = FormatRecovery(fullTimestamp, note.CurrentAp, note.MaxAp);
    }


    private static string FormatRecovery(long fullTimestamp, int current, int max)
    {
        if (max > 0 && current >= max)
        {
            return "已满";
        }
        if (fullTimestamp > 0)
        {
            TimeSpan remain = DateTimeOffset.FromUnixTimeSeconds(fullTimestamp) - DateTimeOffset.Now;
            if (remain > TimeSpan.Zero)
            {
                return $"{FormatTimeSpan(remain)} 后恢复";
            }
            return "即将恢复";
        }
        return "";
    }


    private static string FormatTimeSpan(TimeSpan time)
    {
        if (time.TotalDays >= 1)
        {
            return $"{(int)time.TotalDays} 天 {time.Hours} 小时";
        }
        if (time.TotalHours >= 1)
        {
            return $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}";
        }
        return $"{time.Minutes}:{time.Seconds:00}";
    }


    private static JsonElement GetObject(JsonElement element, string name)
    {
        return element.ValueKind is JsonValueKind.Object
               && element.TryGetProperty(name, out JsonElement value)
               && value.ValueKind is JsonValueKind.Object
            ? value
            : default;
    }


    private static int GetInt32(JsonElement element, string name)
    {
        if (element.ValueKind is not JsonValueKind.Object || !element.TryGetProperty(name, out JsonElement value))
        {
            return 0;
        }
        if (value.ValueKind is JsonValueKind.Number && value.TryGetInt32(out int result))
        {
            return result;
        }
        if (value.ValueKind is JsonValueKind.String && int.TryParse(value.GetString(), out result))
        {
            return result;
        }
        return 0;
    }


    private static long GetLong(JsonElement element, string name)
    {
        if (element.ValueKind is not JsonValueKind.Object || !element.TryGetProperty(name, out JsonElement value))
        {
            return 0;
        }
        if (value.ValueKind is JsonValueKind.Number && value.TryGetInt64(out long result))
        {
            return result;
        }
        if (value.ValueKind is JsonValueKind.String && long.TryParse(value.GetString(), out result))
        {
            return result;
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


    private StoredAccounts ReadStoredAccounts()
    {
        string path = AccountFilePath;
        if (!File.Exists(path))
        {
            return new StoredAccounts();
        }
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = document.RootElement;
        var stored = new StoredAccounts();
        if (root.ValueKind is JsonValueKind.Object
            && root.TryGetProperty("Accounts", out JsonElement accounts)
            && accounts.ValueKind is JsonValueKind.Array)
        {
            stored.CurrentUid = root.TryGetProperty("CurrentUid", out JsonElement current) ? current.GetString() ?? "" : "";
            foreach (JsonElement element in accounts.EnumerateArray())
            {
                StoredAccount? account = ReadStoredAccount(element);
                if (account is not null)
                {
                    stored.Accounts.Add(account);
                }
            }
        }
        return stored;
    }


    private static StoredAccount? ReadStoredAccount(JsonElement element)
    {
        if (element.ValueKind is not JsonValueKind.Object)
        {
            return null;
        }
        string gameBiz = GetString(element, "GameBiz");
        string uid = GetString(element, "Uid");
        string token = GetString(element, "LoginToken");
        if (string.IsNullOrWhiteSpace(gameBiz) || string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(token))
        {
            return null;
        }
        return new StoredAccount
        {
            GameBiz = gameBiz,
            Uid = uid,
            NickName = GetString(element, "NickName"),
            ServerName = GetString(element, "ServerName"),
            LoginToken = token,
        };
    }


    private void WriteStoredAccounts(StoredAccounts accounts)
    {
        string path = AccountFilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(accounts, JsonOptions), new UTF8Encoding(false));
        File.Move(temp, path, overwrite: true);
    }


    private sealed class StoredAccounts
    {
        public List<StoredAccount> Accounts { get; set; } = [];

        public string CurrentUid { get; set; } = "";
    }


    private sealed class StoredAccount
    {
        public string GameBiz { get; set; } = "";

        public string Uid { get; set; } = "";

        public string NickName { get; set; } = "";

        public string ServerName { get; set; } = "";

        public string LoginToken { get; set; } = "";
    }
}


/// <summary>
/// 已登录的鹰角账号。
/// </summary>
public sealed class HypergryphAccount
{
    public string GameBiz { get; set; } = "";

    public string Uid { get; set; } = "";

    public string NickName { get; set; } = "";

    public string ServerName { get; set; } = "";

    [JsonIgnore]
    public string LoginToken { get; set; } = "";
}

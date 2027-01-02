using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Starward.Features.Database;
using Starward.Features.Gacha.Endfield;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Starward.Features.GameRecord.DailyNote;


/// <summary>
/// 从 SQLite 读取的鹰角通行证绑定（Token 已解密）。
/// </summary>
public sealed class HypergryphStoredBinding
{
    public long PassportId { get; set; }

    public string GameBiz { get; set; } = "";

    public string Uid { get; set; } = "";

    public string NickName { get; set; } = "";

    public string ServerName { get; set; } = "";

    public string LoginToken { get; set; } = "";
}


public sealed record HypergryphBindingInput(string GameBiz, string Uid, string NickName, string ServerName);


/// <summary>
/// 鹰角通行证账号的唯一存储（SQLite）。
/// HypergryphPassport 每个通行证一行，DPAPI 加密的 loginToken 只保存在这里；
/// HypergryphGameBinding 记录该通行证在明日方舟 / 终末地的角色绑定；HypergryphSelection 记录当前选择的角色。
/// 旧的 HypergryphAccount.json、ArknightsAccount.json 与 EndfieldGachaAuth 会在首次访问时无损迁移进这些表，然后删除。
/// </summary>
internal static class HypergryphAccountStore
{
    private static readonly object MigrationLock = new();

    private static bool _migrationAttempted;

    private static readonly ILogger Logger = AppConfig.GetService<ILoggerFactory>().CreateLogger("HypergryphAccountStore");


    public static void EnsureMigrated()
    {
        if (_migrationAttempted)
        {
            return;
        }
        lock (MigrationLock)
        {
            if (_migrationAttempted)
            {
                return;
            }
            try
            {
                MigrateJsonFile("HypergryphAccount.json", MigrateDailyNotesJson);
                MigrateJsonFile("ArknightsAccount.json", MigrateArknightsJson);
                MigrateEndfieldGachaAuthTable();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Migrate legacy Hypergryph accounts to SQLite failed; legacy data was kept.");
            }
            finally
            {
                _migrationAttempted = true;
            }
        }
    }


    private static string GetLegacyPath(string fileName)
    {
        string folder = AppConfig.UserDataFolder ?? AppContext.BaseDirectory;
        return Path.Combine(folder, fileName);
    }


    private static void MigrateJsonFile(string fileName, Action<SqliteConnection, SqliteTransaction> migrate)
    {
        string path = GetLegacyPath(fileName);
        if (!File.Exists(path))
        {
            return;
        }
        try
        {
            using SqliteConnection con = DatabaseService.CreateConnection();
            using SqliteTransaction transaction = con.BeginTransaction();
            migrate(con, transaction);
            transaction.Commit();
        }
        catch (Exception ex)
        {
            // 迁移失败时不删除旧文件，避免丢失账号；下次启动会再次尝试。
            Logger.LogError(ex, "Migrate legacy Hypergryph file {File} failed; the file was kept.", fileName);
            return;
        }
        try
        {
            File.Delete(path);
            Logger.LogInformation("Migrated legacy Hypergryph file {File} into SQLite and deleted it.", fileName);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Delete migrated legacy Hypergryph file {File} failed.", fileName);
        }
    }


    private static void MigrateDailyNotesJson(SqliteConnection con, SqliteTransaction transaction)
    {
        string path = GetLegacyPath("HypergryphAccount.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("Accounts", out JsonElement accounts)
            || accounts.ValueKind != JsonValueKind.Array)
        {
            return;
        }
        foreach (JsonElement item in accounts.EnumerateArray())
        {
            string raw = item.GetRawText();
            string gameBiz = GetJsonString(item, "GameBiz");
            string uid = GetJsonString(item, "Uid");
            string tokenBase64 = GetJsonString(item, "LoginToken");
            if (string.IsNullOrWhiteSpace(gameBiz) || string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(tokenBase64))
            {
                ArchiveLegacyEntry(con, transaction, "HypergryphAccount.json", uid, raw, "缺少 GameBiz、Uid 或 LoginToken");
                continue;
            }
            byte[] protectedToken;
            string loginToken;
            try
            {
                protectedToken = Convert.FromBase64String(tokenBase64);
                loginToken = EndfieldTokenProtector.Unprotect(protectedToken);
                if (string.IsNullOrWhiteSpace(loginToken))
                {
                    throw new InvalidDataException("Empty login token.");
                }
            }
            catch (Exception ex)
            {
                ArchiveLegacyEntry(con, transaction, "HypergryphAccount.json", uid, raw, ex.Message);
                continue;
            }
            long passportId = UpsertPassport(con, transaction, loginToken, protectedToken);
            UpsertBinding(con, transaction, passportId, gameBiz, uid, GetJsonString(item, "NickName"), GetJsonString(item, "ServerName"));
        }
    }


    private static void MigrateArknightsJson(SqliteConnection con, SqliteTransaction transaction)
    {
        string path = GetLegacyPath("ArknightsAccount.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return;
        }
        List<JsonElement> items = [];
        string currentUid = "";
        if (root.TryGetProperty("Accounts", out JsonElement accounts) && accounts.ValueKind == JsonValueKind.Array)
        {
            currentUid = GetJsonString(root, "CurrentUid");
            items.AddRange(accounts.EnumerateArray());
        }
        else if (root.TryGetProperty("Uid", out _))
        {
            // 旧版单账号文件直接把账号对象写在根节点。
            items.Add(root);
        }
        foreach (JsonElement item in items)
        {
            string raw = item.GetRawText();
            string uid = GetJsonString(item, "Uid");
            string tokenBase64 = GetJsonString(item, "LoginToken");
            if (string.IsNullOrWhiteSpace(uid) || string.IsNullOrWhiteSpace(tokenBase64))
            {
                ArchiveLegacyEntry(con, transaction, "ArknightsAccount.json", uid, raw, "缺少 Uid 或 LoginToken");
                continue;
            }
            byte[] protectedToken;
            string loginToken;
            try
            {
                protectedToken = Convert.FromBase64String(tokenBase64);
                loginToken = EndfieldTokenProtector.Unprotect(protectedToken);
                if (string.IsNullOrWhiteSpace(loginToken))
                {
                    throw new InvalidDataException("Empty login token.");
                }
            }
            catch (Exception ex)
            {
                ArchiveLegacyEntry(con, transaction, "ArknightsAccount.json", uid, raw, ex.Message);
                continue;
            }
            long passportId = UpsertPassport(con, transaction, loginToken, protectedToken);
            UpsertBinding(con, transaction, passportId, "arknights_cn", uid, GetJsonString(item, "NickName"), GetJsonString(item, "ServerName"));
            if (string.IsNullOrWhiteSpace(currentUid))
            {
                currentUid = uid;
            }
        }
        if (!string.IsNullOrWhiteSpace(currentUid))
        {
            SetSelection(con, transaction, "arknights", currentUid);
        }
    }


    private static void MigrateEndfieldGachaAuthTable()
    {
        using SqliteConnection con = DatabaseService.CreateConnection();
        using SqliteTransaction transaction = con.BeginTransaction();
        if (!TableExists(con, transaction, "EndfieldGachaAuth"))
        {
            return;
        }
        bool hasAccountTable = TableExists(con, transaction, "EndfieldGachaAccount");
        string sql = hasAccountTable
            ? """
              SELECT a.AccountKey AS AccountKey, a.LoginToken AS LoginToken, g.Uid AS Uid, g.RoleName AS RoleName, g.ServerName AS ServerName
              FROM EndfieldGachaAuth a
              LEFT JOIN EndfieldGachaAccount g ON g.AccountKey = a.AccountKey;
              """
            : """
              SELECT AccountKey, LoginToken, NULL AS Uid, NULL AS RoleName, NULL AS ServerName
              FROM EndfieldGachaAuth;
              """;
        List<LegacyEndfieldAuthRow> rows = con.Query<LegacyEndfieldAuthRow>(sql, transaction: transaction).ToList();
        foreach (LegacyEndfieldAuthRow row in rows)
        {
            if (row.LoginToken is null || row.LoginToken.Length == 0)
            {
                continue;
            }
            string loginToken;
            try
            {
                loginToken = EndfieldTokenProtector.Unprotect(row.LoginToken);
                if (string.IsNullOrWhiteSpace(loginToken))
                {
                    throw new InvalidDataException("Empty login token.");
                }
            }
            catch (Exception ex)
            {
                string payload = JsonSerializer.Serialize(new
                {
                    row.AccountKey,
                    LoginToken = Convert.ToBase64String(row.LoginToken),
                    row.Uid,
                });
                ArchiveLegacyEntry(con, transaction, "EndfieldGachaAuth", row.Uid, payload, ex.Message);
                continue;
            }
            long passportId = UpsertPassport(con, transaction, loginToken, row.LoginToken);
            if (!string.IsNullOrWhiteSpace(row.Uid))
            {
                UpsertBinding(con, transaction, passportId, "endfield_cn", row.Uid, row.RoleName ?? "", row.ServerName ?? "");
            }
        }
        con.Execute("DROP TABLE IF EXISTS EndfieldGachaAuth;", transaction: transaction);
        transaction.Commit();
        Logger.LogInformation("Migrated {Count} Endfield auth rows into HypergryphPassport and dropped EndfieldGachaAuth.", rows.Count);
    }


    /// <summary>
    /// 无法解密或字段缺失的旧记录原样归档在 SQLite 中，保证迁移后旧 JSON 可以安全删除而不丢失任何数据。
    /// </summary>
    private static void ArchiveLegacyEntry(SqliteConnection con, SqliteTransaction transaction, string source, string? uid, string payload, string reason)
    {
        con.Execute(
            "INSERT INTO HypergryphLegacyAccount (Source, Uid, Payload, Reason, CreatedTime) VALUES (@source, @uid, @payload, @reason, @createdTime);",
            new { source, uid = uid ?? "", payload, reason, createdTime = DateTimeOffset.Now.ToString("O") }, transaction);
        Logger.LogWarning("Archived legacy Hypergryph account {Uid} from {Source}: {Reason}", uid, source, reason);
    }


    private static bool TableExists(SqliteConnection con, SqliteTransaction? transaction, string table)
    {
        return con.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = @table;", new { table }, transaction) > 0;
    }


    private static string GetJsonString(JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value))
        {
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString() ?? "",
                JsonValueKind.Number => value.GetRawText(),
                _ => "",
            };
        }
        return "";
    }


    private static string TokenHash(string loginToken)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(loginToken)));
    }


    private static long UpsertPassport(SqliteConnection con, SqliteTransaction transaction, string loginToken, byte[] protectedToken)
    {
        string hash = TokenHash(loginToken);
        string now = DateTimeOffset.Now.ToString("O");
        long? existing = con.QueryFirstOrDefault<long?>("SELECT PassportId FROM HypergryphPassport WHERE TokenHash = @hash;", new { hash }, transaction);
        if (existing is long passportId)
        {
            con.Execute("UPDATE HypergryphPassport SET LoginToken = @protectedToken, UpdateTime = @now WHERE PassportId = @passportId;",
                new { protectedToken, now, passportId }, transaction);
            return passportId;
        }
        return con.ExecuteScalar<long>(
            "INSERT INTO HypergryphPassport (TokenHash, LoginToken, UpdateTime) VALUES (@hash, @protectedToken, @now) RETURNING PassportId;",
            new { hash, protectedToken, now }, transaction);
    }


    private static void UpsertBinding(SqliteConnection con, SqliteTransaction transaction, long passportId, string gameBiz, string uid, string? nickName, string? serverName)
    {
        con.Execute(
            """
            INSERT INTO HypergryphGameBinding (PassportId, GameBiz, Uid, NickName, ServerName)
            VALUES (@passportId, @gameBiz, @uid, @nickName, @serverName)
            ON CONFLICT(PassportId, GameBiz, Uid) DO UPDATE SET
                NickName = excluded.NickName,
                ServerName = excluded.ServerName;
            UPDATE HypergryphPassport SET UpdateTime = @now WHERE PassportId = @passportId;
            """,
            new { passportId, gameBiz, uid, nickName = nickName ?? "", serverName = serverName ?? "", now = DateTimeOffset.Now.ToString("O") }, transaction);
    }


    private static void SetSelection(SqliteConnection con, SqliteTransaction? transaction, string module, string uid)
    {
        con.Execute(
            "INSERT INTO HypergryphSelection (Module, Uid) VALUES (@module, @uid) ON CONFLICT(Module) DO UPDATE SET Uid = excluded.Uid;",
            new { module, uid }, transaction);
    }


    /// <summary>
    /// 读取全部（或指定游戏的）通行证绑定，按最近登录时间倒序。
    /// </summary>
    public static List<HypergryphStoredBinding> GetBindings(string? gameBiz = null)
    {
        EnsureMigrated();
        using SqliteConnection con = DatabaseService.CreateConnection();
        List<PassportBindingRow> rows = con.Query<PassportBindingRow>(
            """
            SELECT b.PassportId AS PassportId, b.GameBiz AS GameBiz, b.Uid AS Uid,
                   b.NickName AS NickName, b.ServerName AS ServerName, p.LoginToken AS LoginToken
            FROM HypergryphGameBinding b
            JOIN HypergryphPassport p ON p.PassportId = b.PassportId
            ORDER BY p.UpdateTime DESC, b.GameBiz, b.Uid;
            """).ToList();
        List<HypergryphStoredBinding> result = [];
        foreach (PassportBindingRow row in rows)
        {
            if (!string.IsNullOrEmpty(gameBiz) && !string.Equals(row.GameBiz, gameBiz, StringComparison.Ordinal))
            {
                continue;
            }
            try
            {
                string token = EndfieldTokenProtector.Unprotect(row.LoginToken);
                result.Add(new HypergryphStoredBinding
                {
                    PassportId = row.PassportId,
                    GameBiz = row.GameBiz,
                    Uid = row.Uid,
                    NickName = row.NickName ?? "",
                    ServerName = row.ServerName ?? "",
                    LoginToken = token,
                });
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Decrypt saved Hypergryph account {Uid} failed.", row.Uid);
            }
        }
        return result;
    }


    /// <summary>
    /// 保存一个通行证及其角色绑定。相同 loginToken 会复用同一个 Passport 行，不会重复保存 Token。
    /// </summary>
    public static void SaveBindings(string loginToken, IEnumerable<HypergryphBindingInput> bindings)
    {
        EnsureMigrated();
        List<HypergryphBindingInput> list = bindings.ToList();
        if (list.Count == 0)
        {
            return;
        }
        byte[] protectedToken = EndfieldTokenProtector.Protect(loginToken);
        using SqliteConnection con = DatabaseService.CreateConnection();
        using SqliteTransaction transaction = con.BeginTransaction();
        long passportId = UpsertPassport(con, transaction, loginToken, protectedToken);
        foreach (HypergryphBindingInput binding in list)
        {
            UpsertBinding(con, transaction, passportId, binding.GameBiz, binding.Uid, binding.NickName, binding.ServerName);
        }
        transaction.Commit();
    }


    /// <summary>
    /// 保存一次终末地登录：通行证 Token、终末地绑定与抽卡账号表在同一个事务内更新。
    /// </summary>
    public static void SaveEndfieldAccounts(IReadOnlyList<EndfieldGachaAccount> accounts, string loginToken)
    {
        EnsureMigrated();
        byte[] protectedToken = EndfieldTokenProtector.Protect(loginToken);
        using SqliteConnection con = DatabaseService.CreateConnection();
        using SqliteTransaction transaction = con.BeginTransaction();
        long passportId = UpsertPassport(con, transaction, loginToken, protectedToken);
        foreach (EndfieldGachaAccount account in accounts)
        {
            UpsertBinding(con, transaction, passportId, "endfield_cn", account.Uid, account.RoleName, account.ServerName);
            con.Execute(
                """
                INSERT INTO EndfieldGachaAccount
                (AccountKey, Uid, RoleId, RoleName, ServerId, ServerName, LastSyncTime)
                VALUES (@AccountKey, @Uid, @RoleId, @RoleName, @ServerId, @ServerName, @LastSyncTime)
                ON CONFLICT(AccountKey) DO UPDATE SET
                    Uid = excluded.Uid,
                    RoleId = excluded.RoleId,
                    RoleName = excluded.RoleName,
                    ServerId = excluded.ServerId,
                    ServerName = excluded.ServerName;
                """,
                account, transaction);
        }
        transaction.Commit();
    }


    public static long? GetPassportIdForEndfieldAccount(SqliteConnection con, SqliteTransaction? transaction, string accountKey)
    {
        return con.QueryFirstOrDefault<long?>(
            """
            SELECT b.PassportId
            FROM EndfieldGachaAccount a
            JOIN HypergryphGameBinding b ON b.GameBiz = 'endfield_cn' AND b.Uid = a.Uid
            WHERE a.AccountKey = @accountKey
            ORDER BY b.PassportId DESC
            LIMIT 1;
            """, new { accountKey }, transaction);
    }


    /// <summary>
    /// 通过终末地账号找到对应的通行证 Token（唯一来源：HypergryphPassport）。
    /// </summary>
    public static string? GetSavedLoginTokenForEndfieldAccount(string accountKey)
    {
        EnsureMigrated();
        using SqliteConnection con = DatabaseService.CreateConnection();
        byte[]? protectedToken = con.QueryFirstOrDefault<byte[]>(
            """
            SELECT p.LoginToken
            FROM EndfieldGachaAccount a
            JOIN HypergryphGameBinding b ON b.GameBiz = 'endfield_cn' AND b.Uid = a.Uid
            JOIN HypergryphPassport p ON p.PassportId = b.PassportId
            WHERE a.AccountKey = @accountKey
            ORDER BY p.UpdateTime DESC
            LIMIT 1;
            """, new { accountKey });
        if (protectedToken is null || protectedToken.Length == 0)
        {
            return null;
        }
        try
        {
            return EndfieldTokenProtector.Unprotect(protectedToken);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Decrypt saved Endfield login token failed ({AccountKey}).", accountKey);
            return null;
        }
    }


    public static bool HasSavedLoginTokenForEndfieldAccount(string accountKey)
    {
        return !string.IsNullOrWhiteSpace(GetSavedLoginTokenForEndfieldAccount(accountKey));
    }


    public static string GetSelection(string module)
    {
        EnsureMigrated();
        using SqliteConnection con = DatabaseService.CreateConnection();
        return con.QueryFirstOrDefault<string>("SELECT Uid FROM HypergryphSelection WHERE Module = @module;", new { module }) ?? "";
    }


    public static void SetSelection(string module, string uid)
    {
        EnsureMigrated();
        using SqliteConnection con = DatabaseService.CreateConnection();
        using SqliteTransaction transaction = con.BeginTransaction();
        SetSelection(con, transaction, module, uid);
        transaction.Commit();
    }


    /// <summary>
    /// 删除指定游戏的账号绑定；若通行证已无任何绑定，同时删除通行证（即删除唯一的 Token 记录）。
    /// </summary>
    public static void RemoveBinding(string gameBiz, string uid)
    {
        EnsureMigrated();
        using SqliteConnection con = DatabaseService.CreateConnection();
        using SqliteTransaction transaction = con.BeginTransaction();
        con.Execute("DELETE FROM HypergryphGameBinding WHERE GameBiz = @gameBiz AND Uid = @uid;", new { gameBiz, uid }, transaction);
        con.Execute("DELETE FROM HypergryphPassport WHERE PassportId NOT IN (SELECT DISTINCT PassportId FROM HypergryphGameBinding);", transaction: transaction);
        con.Execute("DELETE FROM HypergryphSelection WHERE Uid = @uid;", new { uid }, transaction);
        transaction.Commit();
    }


    private sealed class PassportBindingRow
    {
        public long PassportId { get; set; }

        public string GameBiz { get; set; } = "";

        public string Uid { get; set; } = "";

        public string? NickName { get; set; }

        public string? ServerName { get; set; }

        public byte[] LoginToken { get; set; } = [];
    }


    private sealed class LegacyEndfieldAuthRow
    {
        public string AccountKey { get; set; } = "";

        public byte[]? LoginToken { get; set; }

        public string? Uid { get; set; }

        public string? RoleName { get; set; }

        public string? ServerName { get; set; }
    }
}

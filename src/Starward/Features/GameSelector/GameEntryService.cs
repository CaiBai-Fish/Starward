using Dapper;
using Starward.Core.HoYoPlay;
using Starward.Features.Database;
using System.Collections.Generic;
using System.Linq;

namespace Starward.Features.GameSelector;

public class GameEntryService
{


    public static List<GameEntry> GetAllEntries()
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Query<GameEntry>("SELECT * FROM GameEntry;").ToList();
    }


    public static List<GameEntry> GetPinnedEntries()
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Query<GameEntry>("SELECT * FROM GameEntry WHERE IsPinned > 0 ORDER BY PinnedOrder;").ToList();
    }


    public static List<GameEntry> GetInstalledEntries()
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.Query<GameEntry>("SELECT * FROM GameEntry WHERE InstallPath IS NOT NULL ORDER BY GameBiz, LauncherId;").ToList();
    }


    public static GameEntry? GetFromId(GameId gameId)
    {
        using var dapper = DatabaseService.CreateConnection();
        return dapper.QuerySingleOrDefault<GameEntry>("SELECT * FROM GameEntry WHERE GameId = @Id;", gameId);
    }


    public static void SaveEntries(IList<GameEntry> entries)
    {
        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        dapper.Execute("""
            INSERT INTO GameEntry (GameId, GameBiz, LauncherId, InstallPath, Removable, IsPinned, PinnedOrder)
            VALUES (@GameId, @GameBiz, @LauncherId, @InstallPath, @Removable, @IsPinned, @PinnedOrder)
            ON CONFLICT DO UPDATE SET InstallPath = excluded.InstallPath,
                                      Removable   = excluded.Removable,
                                      IsPinned    = excluded.IsPinned,
                                      PinnedOrder = excluded.PinnedOrder;
            """, entries, t);
        t.Commit();
    }



    public static void SetInstallPath(GameId gameId, string launcherId, string? installPath, bool removable)
    {
        using var dapper = DatabaseService.CreateConnection();
        dapper.Execute("""
            INSERT INTO GameEntry (GameId, GameBiz, LauncherId, InstallPath, Removable, IsPinned, PinnedOrder)
            VALUES (@GameId, @GameBiz, @LauncherId, @InstallPath, @Removable, @IsPinned, @PinnedOrder)
            ON CONFLICT DO UPDATE SET InstallPath = excluded.InstallPath, Removable = excluded.Removable;
            """, new GameEntry
        {
            GameId = gameId.Id,
            GameBiz = gameId.GameBiz,
            LauncherId = launcherId,
            InstallPath = installPath,
            Removable = removable,
        });
    }



    public static void SetInstallPathNull(GameId gameId)
    {
        try
        {
            using var dapper = DatabaseService.CreateConnection();
            dapper.Execute("UPDATE GameEntry SET InstallPath = NULL, Removable = 0 WHERE GameId = @gameId;", new { gameId = gameId.Id });
        }
        catch { }
    }


    /// <summary>
    /// 保存当前已加载的置顶图标顺序。
    /// 仅更新传入的条目，不清空其他置顶记录：图标列表可能因为渠道信息未加载而不完整，
    /// 全量清零会把未加载的置顶项误删。取消置顶由 <see cref="SetPinned"/> 单独写入。
    /// </summary>
    public static void SavePinnedIcons(IList<PinnedGameIcon> icons)
    {
        List<GameEntry> list = new(icons.Count);
        for (int i = 0; i < icons.Count; i++)
        {
            PinnedGameIcon item = icons[i];
            list.Add(new GameEntry
            {
                GameId = item.GameId.Id,
                GameBiz = item.GameId.GameBiz,
                LauncherId = item.LauncherId,
                IsPinned = true,
                PinnedOrder = i + 1,
            });
        }
        using var dapper = DatabaseService.CreateConnection();
        using var t = dapper.BeginTransaction();
        dapper.Execute("""
                INSERT INTO GameEntry (GameId, GameBiz, LauncherId, InstallPath, Removable, IsPinned, PinnedOrder)
                VALUES (@GameId, @GameBiz, @LauncherId, @InstallPath, @Removable, @IsPinned, @PinnedOrder)
                ON CONFLICT DO UPDATE SET IsPinned = excluded.IsPinned, PinnedOrder = excluded.PinnedOrder;
                """, list, t);
        t.Commit();
    }


    /// <summary>
    /// 设置单个游戏的置顶状态。
    /// </summary>
    public static void SetPinned(GameId gameId, bool isPinned)
    {
        try
        {
            using var dapper = DatabaseService.CreateConnection();
            dapper.Execute("""
                UPDATE GameEntry
                SET IsPinned = @isPinned, PinnedOrder = CASE WHEN @isPinned THEN PinnedOrder ELSE 0 END
                WHERE GameId = @gameId;
                """, new { gameId = gameId.Id, isPinned });
        }
        catch { }
    }







}
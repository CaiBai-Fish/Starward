namespace Starward.Core.GameRecord.HYG;

public interface IHYGRecordClient
{

    /// <summary>
    /// 获取游戏账号信息
    /// </summary>
    Task<List<GameRecordRole>> GetGameRolesAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default);


    /// <summary>
    /// 获取游戏账号头像
    /// </summary>
    Task<string> GetGameRoleHeadIconAsync(GameRecordRole role, CancellationToken cancellationToken = default);


}

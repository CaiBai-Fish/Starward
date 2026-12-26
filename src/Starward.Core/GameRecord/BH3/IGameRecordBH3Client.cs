using Starward.Core.GameRecord.BH3.DailyNote;

namespace Starward.Core.GameRecord.BH3;

public interface IGameRecordBH3Client : IGameRecordClient
{

    /// <summary>
    /// 崩坏3实时便笺
    /// </summary>
    /// <param name="role"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task<BH3DailyNote> GetBH3DailyNoteAsync(GameRecordRole role, CancellationToken cancellationToken = default);


    /// <summary>
    /// 崩坏3超弦空间战绩
    /// </summary>
    public Task<BH3NewAbyssInfo> GetBH3NewAbyssInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default);


    /// <summary>
    /// 崩坏3记忆战场战绩
    /// </summary>
    public Task<BH3BattleFieldInfo> GetBH3BattleFieldInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default);


    /// <summary>
    /// 崩坏3往世乐土战绩
    /// </summary>
    public Task<BH3GodWarInfo> GetBH3GodWarInfoAsync(GameRecordRole role, CancellationToken cancellationToken = default);

}

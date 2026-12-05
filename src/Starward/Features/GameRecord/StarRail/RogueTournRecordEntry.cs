using Starward.Core.GameRecord.StarRail.RogueTourn;
using System.Collections.Generic;

namespace Starward.Features.GameRecord.StarRail;

/// <summary>
/// 差分宇宙战绩列表项，记录所属的演算类型。
/// </summary>
public sealed class RogueTournRecordEntry
{

    public RogueTournRecordEntry(string groupTitle, string? weeklyName, RogueTournRecord record, IReadOnlyList<string>? weeklyBuffDesc = null)
    {
        GroupTitle = groupTitle;
        WeeklyName = weeklyName;
        Record = record;
        WeeklyBuffDesc = weeklyBuffDesc ?? [];
    }


    /// <summary>
    /// 常规演算、周期演算（本期/上期）
    /// </summary>
    public string GroupTitle { get; }


    /// <summary>
    /// 周期演算名称
    /// </summary>
    public string? WeeklyName { get; }


    /// <summary>
    /// 周期演算的拟合增益说明
    /// </summary>
    public IReadOnlyList<string> WeeklyBuffDesc { get; }


    public RogueTournRecord Record { get; }


    public string StarLevelText => Record.StarLevelText;


    public string FinishTimeText => Record.FinishTime.ToString("yyyy-MM-dd HH:mm");

}

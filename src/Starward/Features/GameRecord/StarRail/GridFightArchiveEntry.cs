using Starward.Core.GameRecord.StarRail.GridFight;
using Starward.Language;

namespace Starward.Features.GameRecord.StarRail;

/// <summary>
/// 货币战争战绩列表项。
/// </summary>
public sealed class GridFightArchiveEntry
{

    public GridFightArchiveEntry(GridFightArchive archive)
    {
        Archive = archive;
    }


    public GridFightArchive Archive { get; }


    public string RankText => Archive.Brief.Division.RankText;


    public string DivisionName => Archive.Brief.Division.NameWithNum;


    public string DivisionIcon => Archive.Brief.Division.Icon;


    public string DivisionIconWithBackground => Archive.Brief.Division.IconWithBackground;


    public string TimeText => Archive.Brief.ArchiveTime;


    public string ModeText => Archive.IsPromotionMode ? Lang.GridFightPage_ModePromotion : Lang.GridFightPage_ModeStandard;


    public string ArchiveRankText => Archive.ArchiveRankText;

}

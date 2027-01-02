using System;
using System.Collections.Generic;

namespace Starward.Features.GameRecord.ArknightsRecord;


public sealed class ArknightsGarrisonRecord
{
    public string ActivityId { get; set; } = "";

    public string VersionId { get; set; } = "";

    public string SeasonName { get; set; } = "";

    public DateTimeOffset StartTime { get; set; }

    public DateTimeOffset EndTime { get; set; }

    public ArknightsGarrisonCareer? Career { get; set; }

    public List<ArknightsGarrisonMatch> Matches { get; set; } = [];
}


public sealed class ArknightsGarrisonCareer
{
    public int MedalCurrent { get; set; }

    public int MedalTotal { get; set; }

    public int BpCurrent { get; set; }

    public int BpTotal { get; set; }

    public int BpPercent { get; set; }

    public string BestMode { get; set; } = "";

    public string BestDifficulty { get; set; } = "";

    public int TotalSingleBattleCnt { get; set; }

    public int TotalSingleBattleWinCnt { get; set; }

    public int TotalSingleBattleHardWinCnt { get; set; }

    public int TotalMultiBattleCnt { get; set; }

    public int TotalMultiBattleWinCnt { get; set; }

    public int TotalMultiBattleHardWinCnt { get; set; }

    public int TotalTrophyCnt { get; set; }

    public int TotalBeLikeCnt { get; set; }

    public List<ArknightsGarrisonNameCount> TopBonds { get; set; } = [];

    public List<ArknightsGarrisonNameCount> TopBands { get; set; } = [];

    public List<ArknightsGarrisonTitle> Titles { get; set; } = [];

    public List<ArknightsGarrisonTitleType> TitleTypes { get; set; } = [];

    public List<string> SpecialBandNames { get; set; } = [];

    public List<string> BandBadges { get; set; } = [];
}


public sealed class ArknightsGarrisonNameCount
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public int Count { get; set; }
}


public sealed class ArknightsGarrisonTitle
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public int Count { get; set; }

    public string Type { get; set; } = "";

    public bool IsSpecial { get; set; }
}


public sealed class ArknightsGarrisonTitleType
{
    public string Type { get; set; } = "";

    public string Label { get; set; } = "";

    public int Count { get; set; }
}


public sealed class ArknightsGarrisonMatch
{
    // 旧版缓存字段，保留以兼容已有本地缓存。
    public long Timestamp { get; set; }

    public int KillCount { get; set; }

    public int Trophy { get; set; }

    public bool Completed { get; set; }

    public string BandId { get; set; } = "";

    public string Id { get; set; } = "";

    public string ModeType { get; set; } = "";

    public string Mode { get; set; } = "";

    public string ModeDifficulty { get; set; } = "";

    public int CompleteState { get; set; }

    public int PassRound { get; set; }

    public long GameStartTs { get; set; }

    public long GameEndTs { get; set; }

    public int? TrophyBefore { get; set; }

    public int? TrophyAfter { get; set; }

    public int CoinCost { get; set; }

    public string BandName { get; set; } = "";

    public string BandEffectName { get; set; } = "";

    public string BandDesc { get; set; } = "";

    public string TitleId { get; set; } = "";

    public string TitleName { get; set; } = "";

    public bool IsFavourite { get; set; }

    public List<string> Events { get; set; } = [];

    public List<ArknightsGarrisonOperator> Operators { get; set; } = [];

    public List<ArknightsGarrisonBond> Bonds { get; set; } = [];

    public List<ArknightsGarrisonBoss> Bosses { get; set; } = [];
}


public sealed class ArknightsGarrisonOperator
{
    public string CharId { get; set; } = "";

    public string ChessId { get; set; } = "";

    public string Name { get; set; } = "";

    public string Profession { get; set; } = "";

    public int Tier { get; set; }

    public bool IsElite { get; set; }

    public int Level { get; set; }

    public int EvolvePhase { get; set; }

    public string SkillId { get; set; } = "";

    public string ModuleId { get; set; } = "";

    public List<ArknightsGarrisonEquip> Equips { get; set; } = [];

    public List<ArknightsGarrisonAbility> Abilities { get; set; } = [];
}


public sealed class ArknightsGarrisonEquip
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Desc { get; set; } = "";

    public bool IsUpgraded { get; set; }
}


public sealed class ArknightsGarrisonAbility
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Desc { get; set; } = "";
}


public sealed class ArknightsGarrisonBond
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Desc { get; set; } = "";

    public int Layer { get; set; }

    public bool Active { get; set; }
}


public sealed class ArknightsGarrisonBoss
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public bool IsHidden { get; set; }

    public bool IsKilled { get; set; }
}

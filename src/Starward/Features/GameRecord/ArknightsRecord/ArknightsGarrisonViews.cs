using System;
using System.Collections.Generic;
using System.Linq;

namespace Starward.Features.GameRecord.ArknightsRecord;


public sealed class ArknightsGarrisonStatView
{
    public string Label { get; set; } = "";

    public string Value { get; set; } = "";

    public string Detail { get; set; } = "";

    public bool HasDetail => !string.IsNullOrWhiteSpace(Detail);
}


public sealed class ArknightsGarrisonTagView
{
    public string Text { get; set; } = "";

    public string Detail { get; set; } = "";
}


public sealed class ArknightsGarrisonOperatorView
{
    public string Name { get; set; } = "";

    public string TierText { get; set; } = "";

    public string EliteText { get; set; } = "";

    public string LevelText { get; set; } = "";

    public string EquipText { get; set; } = "";

    public string AbilityText { get; set; } = "";

    public string Tooltip { get; set; } = "";

    public bool HasTier => !string.IsNullOrWhiteSpace(TierText);

    public bool HasElite => !string.IsNullOrWhiteSpace(EliteText);

    public bool HasEquips => !string.IsNullOrWhiteSpace(EquipText);

    public bool HasAbilities => !string.IsNullOrWhiteSpace(AbilityText);

    public bool HasTooltip => !string.IsNullOrWhiteSpace(Tooltip);
}


public sealed class ArknightsGarrisonMatchView
{
    public string Title { get; set; } = "";

    public string Subtitle { get; set; } = "";

    public string Meta { get; set; } = "";

    public string Value { get; set; } = "";

    public string ResultText { get; set; } = "";

    public string TimeText { get; set; } = "";

    public string TitleText { get; set; } = "";

    public bool HasTitleText => !string.IsNullOrWhiteSpace(TitleText);

    public string StrategyDesc { get; set; } = "";

    public bool HasStrategyDesc => !string.IsNullOrWhiteSpace(StrategyDesc);

    public bool IsFavourite { get; set; }

    public List<ArknightsGarrisonStatView> Stats { get; set; } = [];

    public List<ArknightsGarrisonOperatorView> Operators { get; set; } = [];

    public List<ArknightsGarrisonTagView> Bonds { get; set; } = [];

    public List<ArknightsGarrisonTagView> Bosses { get; set; } = [];

    public List<string> Events { get; set; } = [];

    public bool HasOperators => Operators.Count > 0;

    public bool HasBonds => Bonds.Count > 0;

    public bool HasBosses => Bosses.Count > 0;

    public bool HasEvents => Events.Count > 0;
}


internal static class ArknightsGarrisonViewFactory
{
    public static List<ArknightsGarrisonStatView> BuildOverviewStats(ArknightsGarrisonRecord garrison)
    {
        List<ArknightsGarrisonStatView> stats = [];
        ArknightsGarrisonCareer? career = garrison.Career;
        if (career is not null)
        {
            int total = career.TotalSingleBattleCnt + career.TotalMultiBattleCnt;
            int wins = career.TotalSingleBattleWinCnt + career.TotalMultiBattleWinCnt;
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "总模拟数",
                Value = total.ToString(),
                Detail = total > 0 ? $"通关 {wins} 场 · 通关率 {WinRate(wins, total)}" : "暂无数据",
            });
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "奖杯数量",
                Value = career.TotalTrophyCnt.ToString(),
            });
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "最佳记录",
                Value = FormatBest(career),
            });
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "独立模拟",
                Value = $"{career.TotalSingleBattleCnt} 场",
                Detail = $"通关 {career.TotalSingleBattleWinCnt} 场 · 通关率 {WinRate(career.TotalSingleBattleWinCnt, career.TotalSingleBattleCnt)}",
            });
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "联合模拟",
                Value = $"{career.TotalMultiBattleCnt} 场",
                Detail = $"通关 {career.TotalMultiBattleWinCnt} 场 · 通关率 {WinRate(career.TotalMultiBattleWinCnt, career.TotalMultiBattleCnt)}",
            });
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "已获赞",
                Value = career.TotalBeLikeCnt.ToString(),
            });
            if (career.MedalTotal > 0 || career.MedalCurrent > 0)
            {
                stats.Add(new ArknightsGarrisonStatView
                {
                    Label = "模拟奖章",
                    Value = $"{career.MedalCurrent}/{career.MedalTotal}",
                });
            }
            if (career.BpTotal > 0 || career.BpCurrent > 0 || career.BpPercent > 0)
            {
                stats.Add(new ArknightsGarrisonStatView
                {
                    Label = "模拟等级",
                    Value = $"{career.BpCurrent}/{career.BpTotal}",
                    Detail = $"进度 {career.BpPercent}%",
                });
            }
            if (career.TopBands.Count > 0)
            {
                stats.Add(new ArknightsGarrisonStatView
                {
                    Label = "常用策略",
                    Value = career.TopBands[0].Name,
                    Detail = string.Join(" / ", career.TopBands.Select(x => $"{x.Name} ×{x.Count}")),
                });
            }
            if (career.TopBonds.Count > 0)
            {
                stats.Add(new ArknightsGarrisonStatView
                {
                    Label = "常用盟约",
                    Value = career.TopBonds[0].Name,
                    Detail = string.Join(" / ", career.TopBonds.Select(x => x.Name)),
                });
            }
            if (career.BandBadges.Count > 0)
            {
                stats.Add(new ArknightsGarrisonStatView
                {
                    Label = "策略徽章",
                    Value = $"{career.BandBadges.Count} 枚",
                    Detail = string.Join(" / ", career.BandBadges),
                });
            }
            if (career.SpecialBandNames.Count > 0)
            {
                stats.Add(new ArknightsGarrisonStatView
                {
                    Label = "特殊策略",
                    Value = string.Join(" / ", career.SpecialBandNames),
                });
            }
        }
        else if (garrison.Matches.Count > 0)
        {
            int wins = garrison.Matches.Count(x => x.Completed || x.CompleteState == 1);
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "本地记录",
                Value = $"{garrison.Matches.Count} 场",
                Detail = $"通关 {wins} 场",
            });
        }
        if (stats.Count == 0)
        {
            stats.Add(new ArknightsGarrisonStatView
            {
                Label = "本赛季",
                Value = "暂无数据",
                Detail = "点击左上角账号菜单中的「刷新信息」获取",
            });
        }
        return stats;
    }


    public static List<ArknightsGarrisonTagView> BuildTitleTags(ArknightsGarrisonRecord garrison)
    {
        List<ArknightsGarrisonTagView> tags = [];
        if (garrison.Career is not { } career)
        {
            return tags;
        }
        foreach (ArknightsGarrisonTitle title in career.Titles.Where(x => x.Count > 0).OrderByDescending(x => x.Count))
        {
            tags.Add(new ArknightsGarrisonTagView
            {
                Text = $"{title.Name} ×{title.Count}",
                Detail = title.IsSpecial ? "特殊称号" : "称号",
            });
        }
        return tags;
    }


    public static ArknightsGarrisonMatchView BuildMatchView(ArknightsGarrisonMatch match)
    {
        bool completed = match.CompleteState == 1 || match.Completed;
        string resultText = completed ? "模拟完成" : "模拟中断";
        string modeLabel = ArknightsGarrisonParser.GetModeLabel(match.ModeType);
        string difficultyLabel = !string.IsNullOrWhiteSpace(match.Mode)
            ? match.Mode
            : ArknightsGarrisonParser.GetDifficultyLabel(match.ModeType, match.ModeDifficulty);
        string title = string.IsNullOrWhiteSpace(modeLabel) ? "卫戍协议" : modeLabel;
        if (!string.IsNullOrWhiteSpace(difficultyLabel))
        {
            title += $" · {difficultyLabel}";
        }
        long timestamp = match.GameEndTs > 0 ? match.GameEndTs : match.Timestamp;
        string timeText = timestamp > 0
            ? DateTimeOffset.FromUnixTimeSeconds(timestamp).ToLocalTime().ToString("yyyy-MM-dd HH:mm")
            : "时间未知";
        string durationText = FormatDuration(match.GameStartTs, match.GameEndTs);
        string bandId = match.BandId ?? "";
        string bandName = !string.IsNullOrWhiteSpace(match.BandName)
            ? match.BandName
            : string.IsNullOrWhiteSpace(bandId) ? "未提供" : bandId;
        string bandEffect = match.BandEffectName ?? "";
        string trophyValue = "—";
        string trophyDetail = "";
        if (match.TrophyAfter.HasValue && match.TrophyBefore.HasValue)
        {
            int delta = match.TrophyAfter.Value - match.TrophyBefore.Value;
            trophyValue = delta >= 0 ? $"+{delta}" : delta.ToString();
            trophyDetail = $"{match.TrophyBefore.Value} → {match.TrophyAfter.Value}";
        }
        else if (match.TrophyAfter.HasValue)
        {
            trophyValue = match.TrophyAfter.Value.ToString();
            trophyDetail = "结算后";
        }
        else if (match.Trophy > 0)
        {
            trophyValue = match.Trophy.ToString();
        }
        string killText = match.KillCount > 0 ? match.KillCount.ToString() : "—";
        string roundText = match.PassRound > 0 ? match.PassRound.ToString() : "—";
        string coinText = match.CoinCost > 0 ? match.CoinCost.ToString() : "—";
        List<ArknightsGarrisonStatView> stats =
        [
            new ArknightsGarrisonStatView
            {
                Label = "策略",
                Value = bandName,
                Detail = bandEffect != bandName ? bandEffect : "",
            },
            new ArknightsGarrisonStatView
            {
                Label = "回合",
                Value = roundText,
            },
            new ArknightsGarrisonStatView
            {
                Label = "击杀",
                Value = killText,
            },
            new ArknightsGarrisonStatView
            {
                Label = "奖杯",
                Value = trophyValue,
                Detail = trophyDetail,
            },
            new ArknightsGarrisonStatView
            {
                Label = "模拟币",
                Value = coinText,
            },
            new ArknightsGarrisonStatView
            {
                Label = "用时",
                Value = durationText,
            },
        ];
        ArknightsGarrisonMatchView view = new()
        {
            Title = title,
            Subtitle = $"{bandName} · 击杀 {killText}",
            Meta = $"{timeText} · {resultText} · 奖杯 {trophyValue}",
            Value = resultText,
            ResultText = resultText,
            TimeText = $"{timeText} · 用时 {durationText}",
            TitleText = string.IsNullOrWhiteSpace(match.TitleName) ? "" : $"称号：{match.TitleName}",
            StrategyDesc = match.BandDesc ?? "",
            IsFavourite = match.IsFavourite,
            Stats = stats,
            Operators = match.Operators.Select(BuildOperatorView).ToList(),
            Bonds = match.Bonds.Select(BuildBondView).ToList(),
            Bosses = match.Bosses.Select(BuildBossView).ToList(),
            Events = match.Events.Where(x => !string.IsNullOrWhiteSpace(x)).ToList(),
        };
        return view;
    }


    private static ArknightsGarrisonOperatorView BuildOperatorView(ArknightsGarrisonOperator op)
    {
        string tierText = op.Tier switch
        {
            1 => "Ⅰ 阶",
            2 => "Ⅱ 阶",
            3 => "Ⅲ 阶",
            4 => "Ⅳ 阶",
            5 => "Ⅴ 阶",
            6 => "Ⅵ 阶",
            > 6 => $"{op.Tier} 阶",
            _ => "",
        };
        string eliteText = op.IsElite ? "精锐" : op.Tier > 0 ? "普通" : "";
        List<string> levelParts = [];
        if (op.Level > 0)
        {
            levelParts.Add($"Lv.{op.Level}");
        }
        if (op.EvolvePhase > 0)
        {
            levelParts.Add($"精英{op.EvolvePhase}");
        }
        string profession = ArknightsGarrisonParser.GetProfessionLabel(op.Profession);
        if (!string.IsNullOrWhiteSpace(profession))
        {
            levelParts.Add(profession);
        }
        string equipText = op.Equips.Count > 0
            ? "装备：" + string.Join("、", op.Equips.Select(x => x.IsUpgraded ? $"{x.Name}（升级）" : x.Name))
            : "";
        string abilityText = op.Abilities.Count > 0
            ? "特性：" + string.Join(" / ", op.Abilities.Select(x => x.Name))
            : "";
        List<string> tooltipLines = [];
        foreach (ArknightsGarrisonEquip equip in op.Equips.Where(x => !string.IsNullOrWhiteSpace(x.Desc)))
        {
            tooltipLines.Add($"{(equip.IsUpgraded ? "【升级】" : "")}{equip.Name}：{equip.Desc}");
        }
        foreach (ArknightsGarrisonAbility ability in op.Abilities.Where(x => !string.IsNullOrWhiteSpace(x.Desc)))
        {
            tooltipLines.Add($"{ability.Name}：{ability.Desc}");
        }
        return new ArknightsGarrisonOperatorView
        {
            Name = op.Name,
            TierText = tierText,
            EliteText = eliteText,
            LevelText = string.Join(" · ", levelParts),
            EquipText = equipText,
            AbilityText = abilityText,
            Tooltip = string.Join("\n", tooltipLines),
        };
    }


    private static ArknightsGarrisonTagView BuildBondView(ArknightsGarrisonBond bond)
    {
        string state = bond.Active ? "已激活" : "未激活";
        return new ArknightsGarrisonTagView
        {
            Text = $"{bond.Name} {bond.Layer} 层 · {state}",
            Detail = string.IsNullOrWhiteSpace(bond.Desc) ? state : $"{state}\n{bond.Desc}",
        };
    }


    private static ArknightsGarrisonTagView BuildBossView(ArknightsGarrisonBoss boss)
    {
        string kind = boss.IsHidden ? "隐秘核心" : "领袖";
        return new ArknightsGarrisonTagView
        {
            Text = $"{boss.Name} · {(boss.IsKilled ? "已击败" : "未击败")}",
            Detail = $"{kind} · {(boss.IsKilled ? "已击败" : "未击败")}",
        };
    }


    private static string FormatBest(ArknightsGarrisonCareer career)
    {
        if (!string.IsNullOrWhiteSpace(career.BestMode))
        {
            return career.BestMode;
        }
        if (!string.IsNullOrWhiteSpace(career.BestDifficulty))
        {
            return ArknightsGarrisonParser.GetDifficultyLabel("MULTI", career.BestDifficulty);
        }
        return "暂无数据";
    }


    private static string WinRate(int wins, int total)
    {
        return total > 0 ? $"{100.0 * wins / total:0.#}%" : "—";
    }


    private static string FormatDuration(long startTs, long endTs)
    {
        if (startTs <= 0 || endTs < startTs)
        {
            return "—";
        }
        long seconds = endTs - startTs;
        long hours = seconds / 3600;
        long minutes = seconds % 3600 / 60;
        long secs = seconds % 60;
        if (hours > 0)
        {
            return $"{hours}时{minutes}分";
        }
        if (minutes > 0)
        {
            return $"{minutes}分{secs}秒";
        }
        return $"{secs}秒";
    }
}

using Microsoft.UI.Xaml;
using Starward.Core.GameRecord.ZZZ;
using Starward.Core.GameRecord.ZZZ.ClimbingTower;
using Starward.Core.GameRecord.ZZZ.DeduceV2;
using Starward.Core.GameRecord.ZZZ.HoloBoss;
using Starward.Core.GameRecord.ZZZ.ThresholdSimulation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Starward.Features.GameRecord.ZZZ;

public sealed class ZZZAvatarView
{
    public string ImageUrl { get; set; } = "";

    public string Name { get; set; } = "";

    public string LevelText { get; set; } = "";

    public string Rarity { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string RankText { get; set; } = "";
}


public sealed class DeduceV2AgentView
{
    public string ImageUrl { get; set; } = "";

    public string Rarity { get; set; } = "";
}


public sealed class DeduceV2BondView
{
    public string BondIcon { get; set; } = "";

    public string CountText { get; set; } = "";

    public string Name { get; set; } = "";
}


public sealed class DeduceV2RecordView
{
    public string ChapterText { get; set; } = "";

    public string RoomName { get; set; } = "";

    public string BossIcon { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string Rarity { get; set; } = "";

    public string TimeText { get; set; } = "";

    public List<DeduceV2AgentView> Team1 { get; set; } = [];

    public List<DeduceV2AgentView> Team2 { get; set; } = [];

    public List<DeduceV2BondView> Bonds { get; set; } = [];

    public Visibility BondsVisibility { get; set; } = Visibility.Collapsed;

    public Visibility Team2Visibility { get; set; } = Visibility.Collapsed;

    public Visibility TimeVisibility { get; set; } = Visibility.Collapsed;
}


public sealed class DeduceV2PeriodView
{
    public string Title { get; set; } = "";

    public string PeriodText { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string RankText { get; set; } = "";

    public string NickName { get; set; } = "";

    public string AvatarIcon { get; set; } = "";

    public List<DeduceV2RecordView> Records { get; set; } = [];

    public Visibility RecordsEmptyVisibility { get; set; } = Visibility.Collapsed;
}


public sealed class ThresholdNodeView
{
    public string Name { get; set; } = "";

    public string BossName { get; set; } = "";

    public string BossIcon { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string MaxScoreText { get; set; } = "";

    public string Star { get; set; } = "";

    public string BuffText { get; set; } = "";

    public string TimeText { get; set; } = "";

    public string SubRecordText { get; set; } = "";

    public List<ZZZAvatarView> Units { get; set; } = [];

    public Visibility BuffVisibility { get; set; } = Visibility.Collapsed;

    public Visibility TimeVisibility { get; set; } = Visibility.Collapsed;

    public Visibility UnitsVisibility { get; set; } = Visibility.Collapsed;

    public Visibility BossVisibility { get; set; } = Visibility.Collapsed;
}


public sealed class ThresholdPeriodView
{
    public string Title { get; set; } = "";

    public string PeriodText { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string MaxScoreText { get; set; } = "";

    public string RankText { get; set; } = "";

    public string EndingName { get; set; } = "";

    public string EndingIcon { get; set; } = "";

    public Visibility EndingVisibility { get; set; } = Visibility.Collapsed;

    public ThresholdNodeView? BossNode { get; set; }

    public Visibility BossNodeVisibility { get; set; } = Visibility.Collapsed;

    public List<ThresholdNodeView> MainNodes { get; set; } = [];

    public Visibility MainNodesVisibility { get; set; } = Visibility.Collapsed;

    public List<ThresholdNodeView> Nodes { get; set; } = [];

    public Visibility NodesVisibility { get; set; } = Visibility.Collapsed;

    public Visibility EmptyDetailVisibility { get; set; } = Visibility.Collapsed;
}


public sealed class HoloBossNodeView
{
    public string BossName { get; set; } = "";

    public string BossIcon { get; set; } = "";

    public string StarText { get; set; } = "";

    public string RankText { get; set; } = "";

    public string TimeText { get; set; } = "";

    public string MedalText { get; set; } = "";

    public string MedalIcon { get; set; } = "";

    public List<ZZZAvatarView> Units { get; set; } = [];

    public Visibility UnitsVisibility { get; set; } = Visibility.Collapsed;

    public Visibility RecordVisibility { get; set; } = Visibility.Collapsed;

    public Visibility EmptyVisibility { get; set; } = Visibility.Collapsed;

    public Visibility MedalVisibility { get; set; } = Visibility.Collapsed;

    public Visibility PlaceholderVisibility { get; set; } = Visibility.Collapsed;
}


public sealed class HoloBossPeriodView
{
    public string Title { get; set; } = "";

    public string PeriodText { get; set; } = "";

    public List<HoloBossNodeView> Bosses { get; set; } = [];
}


public sealed class ClimbingTowerSeasonView
{
    public string Title { get; set; } = "";

    public string LayerText { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string RankText { get; set; } = "";

    public string MvpText { get; set; } = "";

    public string MedalIcon { get; set; } = "";

    public List<ZZZAvatarView> Avatars { get; set; } = [];

    public Visibility ScoreVisibility { get; set; } = Visibility.Collapsed;

    public Visibility RankVisibility { get; set; } = Visibility.Collapsed;

    public Visibility MvpVisibility { get; set; } = Visibility.Collapsed;

    public Visibility AvatarsVisibility { get; set; } = Visibility.Collapsed;

    public Visibility MedalVisibility { get; set; } = Visibility.Collapsed;
}


public static class ZZZRecordViewHelper
{
    public static Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public static string RankPercentText(int rankPercent)
    {
        return rankPercent > 0 ? $"{rankPercent / 100.0:0.00}%" : "";
    }

    public static ZZZAvatarView AvatarView(ZZZAvatar avatar)
    {
        return new ZZZAvatarView
        {
            ImageUrl = avatar.RoleSquareUrl,
            LevelText = avatar.Level > 0 ? $"Lv.{avatar.Level}" : "",
            Rarity = avatar.Rarity,
        };
    }

    public static List<ZZZAvatarView> BuildUnits(IEnumerable<ZZZAvatar>? avatars, ZZZBuddy? buddy = null)
    {
        var list = new List<ZZZAvatarView>();
        if (avatars is not null)
        {
            foreach (var avatar in avatars)
            {
                list.Add(AvatarView(avatar));
            }
        }
        if (buddy is not null && !string.IsNullOrWhiteSpace(buddy.RectangleUrl))
        {
            list.Add(new ZZZAvatarView
            {
                ImageUrl = buddy.RectangleUrl,
                LevelText = buddy.Level > 0 ? $"Lv.{buddy.Level}" : "",
                Rarity = buddy.Rarity,
            });
        }
        return list;
    }


    public static DeduceV2PeriodView DeduceV2PeriodView(DeduceV2DetailInfo detail, string title)
    {
        var records = new List<DeduceV2RecordView>();
        foreach (var record in detail.RecordList ?? [])
        {
            if (!HasDeduceRecord(record))
            {
                continue;
            }
            var view = new DeduceV2RecordView
            {
                ChapterText = string.IsNullOrWhiteSpace(record.ChapterName) ? "" : $"第{record.ChapterId}幕 · {record.ChapterName}",
                RoomName = string.IsNullOrWhiteSpace(record.RoomName) ? "未知关卡" : record.RoomName,
                BossIcon = record.BossIcon ?? "",
                ScoreText = record.Score.ToString("N0"),
                Rarity = record.ScoreRarity ?? "",
                TimeText = record.ChallengeTime != DateTime.MinValue ? $"通关时间 {record.ChallengeTime:yyyy-MM-dd HH:mm:ss}" : "",
                Team1 = (record.Team1 ?? []).Select(AgentView).ToList(),
                Team2 = (record.Team2 ?? []).Select(AgentView).ToList(),
                Bonds = (record.BondList ?? []).Select(BondView).ToList(),
            };
            view.TimeVisibility = Visible(view.TimeText.Length > 0);
            view.BondsVisibility = Visible(view.Bonds.Count > 0);
            view.Team2Visibility = Visible(view.Team2.Count > 0);
            records.Add(view);
        }
        string rank = detail.TotalScore > 0 ? RankPercentText(detail.RankPercent) : "";
        string period = detail.StartTime != DateTime.MinValue
            ? (detail.EndTime != DateTime.MinValue ? $"{detail.StartTime:yyyy/MM/dd} - {detail.EndTime:yyyy/MM/dd}" : $"{detail.StartTime:yyyy/MM/dd} 起")
            : "";
        return new DeduceV2PeriodView
        {
            Title = detail.StartTime != DateTime.MinValue ? detail.StartTime.ToString("yyyy-MM-dd") : "暂无数据",
            PeriodText = period,
            ScoreText = detail.TotalScore.ToString("N0"),
            RankText = rank,
            NickName = detail.NickName ?? "",
            AvatarIcon = detail.AvatarIcon ?? "",
            Records = records,
            RecordsEmptyVisibility = Visible(records.Count == 0),
        };
    }

    private static bool HasDeduceRecord(DeduceV2Record record)
    {
        return record.ChallengeTime != DateTime.MinValue
            || record.Score > 0
            || !string.IsNullOrWhiteSpace(record.ScoreRarity)
            || record.Team1?.Count > 0
            || record.Team2?.Count > 0
            || record.BondList?.Count > 0;
    }

    private static DeduceV2AgentView AgentView(DeduceV2Agent agent)
    {
        return new DeduceV2AgentView { ImageUrl = agent.IconUrl, Rarity = agent.Rarity ?? "" };
    }

    private static DeduceV2BondView BondView(DeduceV2Bond bond)
    {
        return new DeduceV2BondView
        {
            BondIcon = bond.BondIcon ?? "",
            CountText = bond.ValidAvatarNum.ToString(),
            Name = bond.BondName ?? "",
        };
    }


    public static ThresholdPeriodView ThresholdPeriodView(ThresholdSimulationDetailInfo? detail, string title)
    {
        detail ??= new ThresholdSimulationDetailInfo();
        ThresholdSimulationBrief brief = detail.Brief ?? new ThresholdSimulationBrief();
        var mainNodes = (detail.MainChallengeRecordList ?? []).Select(x => ThresholdNodeView(x, null)).ToList();
        ThresholdNodeView? bossNode = null;
        if (detail.BossChallengeRecord?.MainChallengeRecord is { } bossRecord)
        {
            bossNode = ThresholdNodeView(bossRecord, detail.BossChallengeRecord.BossInfo);
        }
        string period = brief.StartTime != DateTime.MinValue
            ? (brief.EndTime != DateTime.MinValue ? $"{brief.StartTime:yyyy/MM/dd} - {brief.EndTime:yyyy/MM/dd}" : $"{brief.StartTime:yyyy/MM/dd} 起")
            : "";
        bool hasEnding = brief.HasEndingRecord && !string.IsNullOrWhiteSpace(brief.EndingRecordName);
        string endingIcon = hasEnding ? brief.EndingRecordBgPic ?? "" : "";
        var nodes = new List<ThresholdNodeView>();
        if (bossNode is not null)
        {
            nodes.Add(bossNode);
        }
        nodes.AddRange(mainNodes);
        return new ThresholdPeriodView
        {
            Title = brief.StartTime != DateTime.MinValue ? brief.StartTime.ToString("yyyy-MM-dd") : "暂无数据",
            PeriodText = period,
            ScoreText = brief.TotalScore.ToString("N0"),
            MaxScoreText = brief.MaxScore > 0 ? $" / {brief.MaxScore:N0}" : "",
            RankText = brief.TotalScore > 0 ? RankPercentText(brief.RankPercent) : "",
            EndingName = hasEnding ? brief.EndingRecordName : "",
            EndingIcon = endingIcon,
            EndingVisibility = Visible(hasEnding),
            BossNode = bossNode,
            BossNodeVisibility = Visible(bossNode is not null),
            MainNodes = mainNodes,
            MainNodesVisibility = Visible(mainNodes.Count > 0),
            Nodes = nodes,
            NodesVisibility = Visible(nodes.Count > 0),
            EmptyDetailVisibility = Visible(nodes.Count == 0),
        };
    }

    private static ThresholdNodeView ThresholdNodeView(ThresholdSimulationMainChallengeRecord record, ThresholdSimulationBossInfo? boss)
    {
        var view = new ThresholdNodeView
        {
            Name = record.Name ?? "",
            BossName = boss?.Name ?? "",
            BossIcon = boss?.Icon ?? "",
            ScoreText = record.Score.ToString("N0"),
            MaxScoreText = record.MaxScore > 0 ? $"/ {record.MaxScore:N0}" : "",
            Star = record.Star ?? "",
            BuffText = record.Buff is null ? "" : (string.IsNullOrWhiteSpace(record.Buff.Name) ? record.Buff.Desc ?? "" : record.Buff.Name),
            TimeText = record.ChallengeTime != DateTime.MinValue ? record.ChallengeTime.ToString("yyyy-MM-dd HH:mm") : "",
            SubRecordText = record.SubChallengeRecords is { Count: > 0 } ? string.Join(" · ", record.SubChallengeRecords.Select(x => $"{x.Name} {x.Star}".Trim())) : "",
            Units = BuildUnits(record.AvatarList, record.Buddy),
        };
        view.BuffVisibility = Visible(view.BuffText.Length > 0);
        view.TimeVisibility = Visible(view.TimeText.Length > 0);
        view.UnitsVisibility = Visible(view.Units.Count > 0);
        view.BossVisibility = Visible(!string.IsNullOrWhiteSpace(view.BossName));
        return view;
    }


    public static HoloBossPeriodView HoloBossPeriodView(HoloBossInfo info, string title)
    {
        var bosses = new List<HoloBossNodeView>();
        foreach (var node in info.List ?? [])
        {
            var view = HoloBossNodeView(node);
            bosses.Add(view);
        }
        string period = info.StartTime != DateTime.MinValue
            ? (info.EndTime != DateTime.MinValue ? $"{info.StartTime:yyyy/MM/dd} - {info.EndTime:yyyy/MM/dd}" : $"{info.StartTime:yyyy/MM/dd} 起")
            : "";
        return new HoloBossPeriodView { Title = info.StartTime != DateTime.MinValue ? info.StartTime.ToString("yyyy-MM-dd") : "暂无数据", PeriodText = period, Bosses = bosses };
    }

    private static HoloBossNodeView HoloBossNodeView(HoloBossNode node)
    {
        int star = node.Star;
        bool hasRecord = node.HasRecord;
        var time = node.ChallengeTime;
        string timeText = "";
        if (time?.HasValue == true)
        {
            timeText = time.Duration.TotalHours >= 1 ? time.Duration.ToString(@"h\:mm\:ss") : time.Duration.ToString(@"mm\:ss");
        }
        string medalText = star > 0 && node.Boss?.Medal is { IsNoInjured: true } ? "无伤" : "";
        var units = BuildUnits(node.AvatarList);
        var view = new HoloBossNodeView
        {
            BossName = string.IsNullOrWhiteSpace(node.Boss?.Name) ? "未知首领" : node.Boss.Name,
            BossIcon = node.Boss?.Icon ?? "",
            StarText = star > 0 ? string.Concat(Enumerable.Repeat("★", Math.Min(star, 5))) : "",
            RankText = node.Rank > 0 ? $"全服前 {RankPercentText(node.Rank)}" : "",
            TimeText = timeText,
            MedalText = medalText,
            MedalIcon = node.Boss?.Medal?.MedalIcon ?? "",
            Units = units,
            UnitsVisibility = Visible(units.Count > 0),
            RecordVisibility = Visible(hasRecord),
            EmptyVisibility = Visible(!hasRecord),
            MedalVisibility = Visible(medalText.Length > 0),
            PlaceholderVisibility = Visible(hasRecord && units.Count == 0),
        };
        return view;
    }


    public static List<ClimbingTowerSeasonView> ClimbingTowerSeasons(ClimbingTowerInfo info)
    {
        var list = new List<ClimbingTowerSeasonView>();
        (string title, ClimbingTowerSeasonInfo? season)[] seasons =
        [
            ("S4 赛季", info.S4),
            ("S3 赛季", info.S3),
            ("S2 赛季", info.S2),
            ("S1 赛季", info.S1),
        ];
        foreach (var (title, season) in seasons)
        {
            if (season is null)
            {
                continue;
            }
            int layer = season.LayerInfo?.ClimbingTowerLayer ?? season.ClimbingTowerLayer;
            long score = season.LayerInfo?.TotalScore ?? 0;
            int rankPercent = season.MvpInfo?.RankPercent ?? 0;
            int mvp = season.MvpInfo?.FloorMvpNum ?? 0;
            string medal = season.LayerInfo?.MedalIcon ?? season.MedalIcon ?? "";
            var avatars = new List<ZZZAvatarView>();
            foreach (var item in season.DisplayAvatarRankList ?? [])
            {
                avatars.Add(new ZZZAvatarView
                {
                    ImageUrl = item.Icon,
                    Name = item.Name,
                    Rarity = item.Rarity,
                    ScoreText = item.Score > 0 ? $"{item.Score:N0}" : "",
                    RankText = item.RankPercent > 0 ? $"前 {RankPercentText(item.RankPercent)}" : "",
                });
            }
            list.Add(new ClimbingTowerSeasonView
            {
                Title = title,
                LayerText = layer > 0 ? $"{layer} 层" : "",
                ScoreText = score > 0 ? $"{score:N0}" : "",
                RankText = rankPercent > 0 ? $"全服前 {RankPercentText(rankPercent)}" : "",
                MvpText = mvp > 0 ? $"MVP {mvp}" : "",
                MedalIcon = medal,
                Avatars = avatars,
                ScoreVisibility = Visible(score > 0),
                RankVisibility = Visible(rankPercent > 0),
                MvpVisibility = Visible(mvp > 0),
                AvatarsVisibility = Visible(avatars.Count > 0),
                MedalVisibility = Visible(!string.IsNullOrWhiteSpace(medal)),
            });
        }
        return list;
    }
}

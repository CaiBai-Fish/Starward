using Starward.Core.GameRecord.BH3;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Starward.Features.GameRecord.BH3;

/// <summary>崩坏3战绩页面共用的头像卡视图。</summary>
public sealed class BH3AvatarView
{
    public string Name { get; set; } = "";

    public string ImageUrl { get; set; } = "";

    public string StarText { get; set; } = "";

    public string GradeText { get; set; } = "";

    public string GradeImage { get; set; } = "";

    public string RoleTag { get; set; } = "";

    public string ExtraText { get; set; } = "";
}


public sealed class BH3NewAbyssReportView
{
    public string TimeText { get; set; } = "";

    public string DateText { get; set; } = "";

    public string TitleText { get; set; } = "";

    public string BossName { get; set; } = "";

    public string BossIcon { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string GradeText { get; set; } = "";

    public string RankText { get; set; } = "";

    public string CupText { get; set; } = "";

    public string CupChangeText { get; set; } = "";

    public IReadOnlyList<BH3AvatarView> Units { get; set; } = [];
}


public sealed class BH3BattleFieldReportView
{
    public string TimeText { get; set; } = "";

    public string DateText { get; set; } = "";

    public string GroupTitle { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string RankText { get; set; } = "";

    public string PercentText { get; set; } = "";

    public IReadOnlyList<BH3BattleFieldNodeView> Nodes { get; set; } = [];
}


public sealed class BH3BattleFieldNodeView
{
    public string BossName { get; set; } = "";

    public string BossIcon { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public IReadOnlyList<BH3AvatarView> Units { get; set; } = [];
}


public sealed class BH3GodWarRecordView
{
    public string TitleText { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string TimeText { get; set; } = "";

    public string CostTimeText { get; set; } = "";

    public IReadOnlyList<BH3AvatarView> Units { get; set; } = [];
}


public sealed class BH3GodWarTranscriptView
{
    public string Name { get; set; } = "";

    public string ImageUrl { get; set; } = "";

    public string StarText { get; set; } = "";

    public string GradeImage { get; set; } = "";

    public string LevelText { get; set; } = "";

    public string ScoreText { get; set; } = "";

    public string SuccessText { get; set; } = "";
}


public sealed class BH3GodWarCollectionView
{
    public string Name { get; set; } = "";

    public string ProgressText { get; set; } = "";
}


public static class BH3RecordViewHelper
{
    private static readonly string[] AbyssGradeNames = ["", "禁忌", "原罪I", "原罪II", "原罪III", "苦痛I", "苦痛II", "苦痛III", "红莲", "寂灭"];

    private static readonly Dictionary<int, string> GodWarDifficultyNames = new()
    {
        [303] = "沦没",
        [304] = "戒约",
        [305] = "侵蚀",
        [306] = "终尽",
    };


    public static string AbyssGradeName(int level)
    {
        return level >= 1 && level < AbyssGradeNames.Length ? AbyssGradeNames[level] : $"段位 {level}";
    }


    public static string GodWarDifficultyName(int level)
    {
        return GodWarDifficultyNames.TryGetValue(level, out string? name) ? name : $"难度 {level}";
    }


    public static string TimeText(long unixSeconds)
    {
        if (unixSeconds <= 0)
        {
            return "";
        }
        return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    }


    public static string DateText(long unixSeconds)
    {
        if (unixSeconds <= 0)
        {
            return "";
        }
        return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }


    public static string ScoreText(int score) => score.ToString("N0", CultureInfo.InvariantCulture);


    public static string BattleAreaName(int area)
    {
        return area switch
        {
            1 => "低级区",
            2 => "中级区",
            3 => "高级区",
            4 => "终级区",
            _ => $"{area}区",
        };
    }


    public static string GradeLabel(int rank)
    {
        return rank switch
        {
            1 => "B",
            2 => "A",
            3 => "S",
            4 => "SS",
            5 => "SSS",
            _ => "",
        };
    }


    public static string GradeIcon(int rank)
    {
        return rank is >= 1 and <= 5 ? $"ms-appx:///Assets/Image/Record/bh3_grade_{rank}.png" : "";
    }


    public static BH3AvatarView AvatarView(BH3Avatar? avatar, string roleTag = "")
    {
        avatar ??= new BH3Avatar();
        return new BH3AvatarView
        {
            Name = string.IsNullOrWhiteSpace(avatar.Name) ? "未知装甲" : avatar.Name,
            ImageUrl = avatar.ImageUrl,
            GradeText = GradeLabel(avatar.Star),
            GradeImage = GradeIcon(avatar.Star),
            RoleTag = roleTag,
        };
    }


    public static BH3AvatarView ElfView(BH3Elf? elf, string roleTag = "")
    {
        return new BH3AvatarView
        {
            Name = elf is null || string.IsNullOrWhiteSpace(elf.Name) ? "人偶" : elf.Name,
            ImageUrl = elf?.Avatar ?? "",
            StarText = elf is { Star: > 0 } ? $"★{elf.Star}" : "",
            RoleTag = roleTag,
        };
    }


    public static List<BH3AvatarView> BuildUnits(IEnumerable<BH3Avatar>? lineup, BH3Elf? elf = null)
    {
        var list = new List<BH3AvatarView>();
        if (lineup is not null)
        {
            foreach (var avatar in lineup)
            {
                list.Add(AvatarView(avatar));
            }
        }
        if (elf?.HasAvatar == true)
        {
            list.Add(ElfView(elf));
        }
        return list;
    }


    public static BH3NewAbyssReportView NewAbyssReportView(BH3NewAbyssReport report)
    {
        var units = BuildUnits(report.Lineup, report.Elf);
        string change = report.SettledCupNumber == 0 ? "" : (report.SettledCupNumber > 0 ? $"+{report.SettledCupNumber}" : report.SettledCupNumber.ToString());
        string grade = AbyssGradeName(report.Level);
        return new BH3NewAbyssReportView
        {
            TimeText = TimeText(report.UpdatedTimeSecond),
            DateText = DateText(report.UpdatedTimeSecond),
            TitleText = $"终级区 · {grade} · 超弦空间",
            BossName = string.IsNullOrWhiteSpace(report.Boss?.Name) ? "未知首领" : report.Boss.Name,
            BossIcon = report.Boss?.Avatar ?? "",
            ScoreText = ScoreText(report.Score),
            GradeText = grade,
            RankText = report.Rank > 0 ? $"第 {report.Rank} 名" : "",
            CupText = $"{report.CupNumber}",
            CupChangeText = change,
            Units = units,
        };
    }


    public static BH3BattleFieldReportView BattleFieldReportView(BH3BattleFieldReport report)
    {
        var nodes = new List<BH3BattleFieldNodeView>();
        foreach (var node in report.BattleInfos ?? [])
        {
            nodes.Add(new BH3BattleFieldNodeView
            {
                BossName = string.IsNullOrWhiteSpace(node.Boss?.Name) ? "未知首领" : node.Boss.Name,
                BossIcon = node.Boss?.Avatar ?? "",
                ScoreText = ScoreText(node.Score),
                Units = BuildUnits(node.Lineup, node.Elf),
            });
        }
        string scoreText = ScoreText(report.Score);
        return new BH3BattleFieldReportView
        {
            TimeText = TimeText(report.TimeSecond),
            DateText = DateText(report.TimeSecond),
            GroupTitle = $"{BattleAreaName(report.Area)}组 · 总得分 {scoreText}",
            ScoreText = scoreText,
            RankText = report.Rank > 0 ? $"第 {report.Rank} 名" : "",
            PercentText = report.RankingPercentage > 0 ? $"前 {report.RankingPercentage:0.##}%" : "",
            Nodes = nodes,
        };
    }


    public static BH3GodWarRecordView GodWarRecordView(BH3GodWarRecord record)
    {
        var units = new List<BH3AvatarView>();
        if (record.MainAvatar is not null)
        {
            units.Add(AvatarView(record.MainAvatar, "出战"));
        }
        if (record.SupportAvatars is not null)
        {
            foreach (var support in record.SupportAvatars)
            {
                units.Add(AvatarView(support, "支援"));
            }
        }
        if (record.Elf?.HasAvatar == true)
        {
            units.Add(ElfView(record.Elf, "人偶"));
        }
        return new BH3GodWarRecordView
        {
            TitleText = GodWarDifficultyName(record.PunishLevel),
            ScoreText = ScoreText(record.Score),
            TimeText = TimeText(record.SettleTimeSecond),
            CostTimeText = record.CostTime > 0 ? TimeSpan.FromSeconds(record.CostTime).ToString(@"mm\:ss") : "",
            Units = units,
        };
    }


    public static BH3GodWarTranscriptView GodWarTranscriptView(BH3GodWarAvatarTranscript item)
    {
        return new BH3GodWarTranscriptView
        {
            Name = string.IsNullOrWhiteSpace(item.Avatar?.Name) ? "未知装甲" : item.Avatar.Name,
            ImageUrl = item.Avatar?.ImageUrl ?? "",
            GradeImage = item.Avatar is null ? "" : GradeIcon(item.Avatar.Star),
            LevelText = $"Lv.{item.Level}",
            ScoreText = ScoreText(item.MaxChallengeScore),
            SuccessText = item.ChallengeSuccessTimes > 0 ? $"通关 {item.ChallengeSuccessTimes} 次" : "",
        };
    }


    public static BH3GodWarCollectionView GodWarCollectionView(BH3GodWarCollection item)
    {
        string name = item.Type switch
        {
            "Evnet" or "Event" => "事件",
            "Text" => "文本",
            "Buff" => "增益",
            "Item" => "道具",
            _ => string.IsNullOrWhiteSpace(item.Type) ? "其他" : item.Type,
        };
        return new BH3GodWarCollectionView
        {
            Name = name,
            ProgressText = $"{item.CollectedNumber}/{item.TotalNumber}",
        };
    }

}

using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournBasicInfo
{

    /// <summary>
    /// 拟合等级
    /// </summary>
    [JsonPropertyName("season_level")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int SeasonLevel { get; set; }


    /// <summary>
    /// 本期额外拟合值
    /// </summary>
    [JsonPropertyName("weekly_score")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int WeeklyScore { get; set; }


    /// <summary>
    /// 本期额外拟合值上限
    /// </summary>
    [JsonPropertyName("weekly_score_max")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int WeeklyScoreMax { get; set; }


    [JsonPropertyName("possibility_gallery_progress")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int PossibilityGalleryProgress { get; set; }


    [JsonPropertyName("possibility_gallery_finished")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int PossibilityGalleryFinished { get; set; }


    [JsonPropertyName("possibility_gallery_total")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int PossibilityGalleryTotal { get; set; }


    [JsonPropertyName("skill_tree_activated")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int SkillTreeActivated { get; set; }


    [JsonPropertyName("season_task_finished")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int SeasonTaskFinished { get; set; }


    [JsonPropertyName("season_task_total")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int SeasonTaskTotal { get; set; }


    [JsonPropertyName("titan_current")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int TitanCurrent { get; set; }


    [JsonPropertyName("titan_total")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int TitanTotal { get; set; }


    /// <summary>
    /// 本期首通奖励是否已领取
    /// </summary>
    [JsonPropertyName("finished_weekly")]
    public bool FinishedWeekly { get; set; }


    [JsonPropertyName("rogue_tourn_exp_is_full")]
    public bool RogueTournExpIsFull { get; set; }


    /// <summary>
    /// 常规演算最近一次战绩摘要
    /// </summary>
    [JsonPropertyName("normal_record_brief")]
    public RogueTournRecordBrief NormalRecordBrief { get; set; } = new();


    /// <summary>
    /// 周期演算最近一次战绩摘要
    /// </summary>
    [JsonPropertyName("weekly_record_brief")]
    public RogueTournRecordBrief WeeklyRecordBrief { get; set; } = new();


    [JsonPropertyName("season_title_list")]
    public List<RogueTournSeasonTitle> SeasonTitleList { get; set; } = new();


    /// <summary>
    /// 当前课题名称
    /// </summary>
    [JsonIgnore]
    public string CurrentSeasonName => SeasonTitleList?.FirstOrDefault()?.SeasonName ?? "";


    /// <summary>
    /// 当前课题图标
    /// </summary>
    [JsonIgnore]
    public string CurrentSeasonIcon => SeasonTitleList?.FirstOrDefault()?.Icon ?? NormalRecordBrief?.Icon ?? "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

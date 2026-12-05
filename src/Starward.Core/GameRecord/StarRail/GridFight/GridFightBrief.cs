using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightBrief
{

    /// <summary>
    /// 晋升等级
    /// </summary>
    [JsonPropertyName("season_level")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int SeasonLevel { get; set; }


    /// <summary>
    /// 本期积分
    /// </summary>
    [JsonPropertyName("weekly_score_cur")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int WeeklyScoreCurrent { get; set; }


    [JsonPropertyName("weekly_score_max")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int WeeklyScoreMax { get; set; }


    /// <summary>
    /// 职级
    /// </summary>
    [JsonPropertyName("division")]
    public GridFightDivision Division { get; set; } = new();


    /// <summary>
    /// 数据银行收集进度
    /// </summary>
    [JsonPropertyName("handbook_progress")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int HandbookProgress { get; set; }


    /// <summary>
    /// 羁绊链路收集进度
    /// </summary>
    [JsonPropertyName("trait_progress")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int TraitProgress { get; set; }


    /// <summary>
    /// 预期收益
    /// </summary>
    [JsonPropertyName("quest_cur")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int QuestCurrent { get; set; }


    [JsonPropertyName("quest_max")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int QuestMax { get; set; }


    [JsonPropertyName("unlocked")]
    public bool Unlocked { get; set; }


    [JsonPropertyName("has_played")]
    public bool HasPlayed { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

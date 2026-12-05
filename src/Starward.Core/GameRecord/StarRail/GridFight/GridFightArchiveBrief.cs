using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightArchiveBrief
{

    [JsonPropertyName("division")]
    public GridFightDivision Division { get; set; } = new();


    /// <summary>
    /// 是否为快速博弈
    /// </summary>
    [JsonPropertyName("is_promotion")]
    public bool IsPromotion { get; set; }


    /// <summary>
    /// <c>ArchiveTypePromotion</c> 为快速博弈，其余为标准博弈
    /// </summary>
    [JsonPropertyName("archive_type")]
    public string ArchiveType { get; set; } = "";


    [JsonPropertyName("archive_time")]
    public string ArchiveTime { get; set; } = "";


    [JsonPropertyName("archive_time_ts")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? ArchiveTimeTimestamp { get; set; }


    [JsonPropertyName("archive_rank")]
    public string ArchiveRank { get; set; } = "";


    /// <summary>
    /// 小队生命值
    /// </summary>
    [JsonPropertyName("remain_hp")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int RemainHp { get; set; }


    /// <summary>
    /// 总经济
    /// </summary>
    [JsonPropertyName("total_coin")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int TotalCoin { get; set; }


    /// <summary>
    /// 阵容价值
    /// </summary>
    [JsonPropertyName("lineup_coin")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int LineupCoin { get; set; }


    [JsonIgnore]
    public bool IsPromotionMode => IsPromotion || ArchiveType is "ArchiveTypePromotion";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

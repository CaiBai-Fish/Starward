using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightArchive
{

    /// <summary>
    /// <c>ArchiveTypePromotion</c> 为快速博弈，其余为标准博弈
    /// </summary>
    [JsonPropertyName("archive_type")]
    public string ArchiveType { get; set; } = "";


    [JsonPropertyName("brief")]
    public GridFightArchiveBrief Brief { get; set; } = new();


    [JsonPropertyName("lineup")]
    public GridFightLineup Lineup { get; set; } = new();


    [JsonIgnore]
    public bool IsPromotionMode => ArchiveType is "ArchiveTypePromotion" || Brief.IsPromotionMode;


    /// <summary>
    /// 结算评级，例如 <c>SSS</c>
    /// </summary>
    [JsonIgnore]
    public string ArchiveRankText
    {
        get
        {
            const string prefix = "GridFightArchiveRank";
            string rank = Brief.ArchiveRank;
            return rank.StartsWith(prefix, StringComparison.Ordinal) ? rank[prefix.Length..] : rank;
        }
    }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

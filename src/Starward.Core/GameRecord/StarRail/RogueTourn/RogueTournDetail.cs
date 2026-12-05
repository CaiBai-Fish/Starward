using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournDetail
{

    [JsonPropertyName("challenge_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? ChallengeId { get; set; }


    /// <summary>
    /// 周期演算名称
    /// </summary>
    [JsonPropertyName("weekly_name")]
    public string WeeklyName { get; set; } = "";


    /// <summary>
    /// 周期演算拟合增益说明
    /// </summary>
    [JsonPropertyName("weekly_buff_desc")]
    public List<string> WeeklyBuffDesc { get; set; } = new();


    [JsonPropertyName("weekly_challenge_counts")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? WeeklyChallengeCounts { get; set; }


    [JsonPropertyName("records")]
    public List<RogueTournRecord> Records { get; set; } = new();


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

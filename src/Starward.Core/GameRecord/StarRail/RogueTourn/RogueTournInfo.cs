using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

/// <summary>
/// 差分宇宙战绩，对应米游社 <c>game_record/app/hkrpg/api/rogue_tourn</c> 接口。
/// </summary>
public class RogueTournInfo
{

    [JsonPropertyName("role")]
    public RogueTournRole Role { get; set; } = null!;


    [JsonPropertyName("basic")]
    public RogueTournBasicInfo BasicInfo { get; set; } = null!;


    /// <summary>
    /// 常规演算战绩
    /// </summary>
    [JsonPropertyName("normal_detail")]
    public RogueTournDetail NormalDetail { get; set; } = new();


    /// <summary>
    /// 本期周期演算战绩
    /// </summary>
    [JsonPropertyName("cur_week_detail")]
    public RogueTournDetail CurrentWeekDetail { get; set; } = new();


    /// <summary>
    /// 上期周期演算战绩
    /// </summary>
    [JsonPropertyName("last_week_detail")]
    public RogueTournDetail LastWeekDetail { get; set; } = new();


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

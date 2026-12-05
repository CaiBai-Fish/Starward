using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournSeasonTitle
{

    [JsonPropertyName("season_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? SeasonId { get; set; }


    [JsonPropertyName("season_level")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? SeasonLevel { get; set; }


    [JsonPropertyName("season_name")]
    public string SeasonName { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

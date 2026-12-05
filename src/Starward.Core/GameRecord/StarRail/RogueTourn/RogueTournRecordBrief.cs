using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournRecordBrief
{

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("common_info_v2")]
    public RogueTournCommonInfoV2? CommonInfoV2 { get; set; }


    /// <summary>
    /// 星阶，例如 <c>X5</c>
    /// </summary>
    [JsonIgnore]
    public string StarLevelText => CommonInfoV2 is { Level: > 0 } info ? $"X{info.Level}" : "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

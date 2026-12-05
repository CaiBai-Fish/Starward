using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournRoomCard
{

    [JsonPropertyName("bg_color")]
    public string BgColor { get; set; } = "";


    [JsonPropertyName("icon_path")]
    public string IconPath { get; set; } = "";


    [JsonPropertyName("type_name")]
    public string TypeName { get; set; } = "";


    [JsonPropertyName("level")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Level { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

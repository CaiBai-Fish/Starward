using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournMiracle
{

    [JsonPropertyName("rank")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Rank { get; set; }


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

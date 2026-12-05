using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournRole
{

    [JsonPropertyName("server")]
    public string Server { get; set; } = "";


    [JsonPropertyName("nickname")]
    public string Nickname { get; set; } = "";


    [JsonPropertyName("level")]
    public int Level { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

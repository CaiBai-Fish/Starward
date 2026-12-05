using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightRoleInfo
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

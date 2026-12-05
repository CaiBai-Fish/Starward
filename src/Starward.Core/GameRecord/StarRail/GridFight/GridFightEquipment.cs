using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightEquipment
{

    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

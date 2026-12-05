using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournBuffGroup
{

    [JsonPropertyName("base_type")]
    public RogueTournBuffType BaseType { get; set; } = new();


    [JsonPropertyName("items")]
    public List<RogueTournBuffItem> Items { get; set; } = new();


    [JsonIgnore]
    public string DisplayName => (BaseType?.Name ?? "").TrimStart('●', '・', '·').Trim();


    [JsonIgnore]
    public int ItemCount => Items?.Count ?? 0;


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

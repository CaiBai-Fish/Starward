using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournAvatar
{

    [JsonPropertyName("id")]
    public int Id { get; set; }


    [JsonPropertyName("avatar_id")]
    public int AvatarId { get; set; }


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("level")]
    public int Level { get; set; }


    [JsonPropertyName("rarity")]
    public int Rarity { get; set; }


    [JsonPropertyName("element")]
    public string Element { get; set; } = "";


    [JsonPropertyName("rank")]
    public int Rank { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

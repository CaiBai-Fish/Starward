using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournBuffItem
{

    [JsonPropertyName("id")]
    public int Id { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonPropertyName("rank")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Rank { get; set; }


    [JsonPropertyName("is_evoluted")]
    public bool IsEvoluted { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

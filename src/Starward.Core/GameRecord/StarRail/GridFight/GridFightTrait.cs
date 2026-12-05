using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightTrait
{

    [JsonPropertyName("trait_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? TraitId { get; set; }


    [JsonPropertyName("trait_name")]
    public string TraitName { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("quality")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Quality { get; set; }


    [JsonPropertyName("trait_count")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int TraitCount { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightAugment
{

    [JsonPropertyName("augment_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? AugmentId { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("quality")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Quality { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

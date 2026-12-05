using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournCommonInfoV2
{

    [JsonPropertyName("area_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? AreaId { get; set; }


    [JsonPropertyName("exist_data")]
    public bool ExistData { get; set; }


    [JsonPropertyName("level")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Level { get; set; }


    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Id { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

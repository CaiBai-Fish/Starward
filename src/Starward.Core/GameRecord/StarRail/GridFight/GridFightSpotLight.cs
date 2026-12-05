using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightSpotLight
{

    [JsonPropertyName("spot_light_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? SpotLightId { get; set; }


    [JsonPropertyName("role_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? RoleId { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("role_icon")]
    public string RoleIcon { get; set; } = "";


    [JsonPropertyName("desc")]
    public string Description { get; set; } = "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

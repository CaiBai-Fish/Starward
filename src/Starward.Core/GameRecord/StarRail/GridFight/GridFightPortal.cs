using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightPortal
{

    [JsonPropertyName("portal_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? PortalId { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

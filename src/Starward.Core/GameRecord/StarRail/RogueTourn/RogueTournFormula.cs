using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournFormula
{

    [JsonPropertyName("formula_category")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? FormulaCategory { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("sub_icon")]
    public string? SubIcon { get; set; }


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

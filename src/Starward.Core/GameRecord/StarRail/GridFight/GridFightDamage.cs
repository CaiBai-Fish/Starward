using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightDamage
{

    [JsonPropertyName("id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? Id { get; set; }


    [JsonPropertyName("damage")]
    [JsonConverter(typeof(FlexibleDoubleJsonConverter))]
    public double Damage { get; set; }


    /// <summary>
    /// <c>DamageTypeTrait</c>、<c>DamageTypeAugment</c> 等
    /// </summary>
    [JsonPropertyName("damage_type")]
    public string DamageType { get; set; } = "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightRole
{

    [JsonPropertyName("role_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? RoleId { get; set; }


    [JsonPropertyName("avatar_id")]
    [JsonConverter(typeof(FlexibleStringJsonConverter))]
    public string? AvatarId { get; set; }


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("rarity")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Rarity { get; set; }


    [JsonPropertyName("star")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Star { get; set; }


    [JsonPropertyName("is_trial")]
    public bool IsTrial { get; set; }


    [JsonPropertyName("equip_list")]
    public List<GridFightEquipment> EquipList { get; set; } = new();


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

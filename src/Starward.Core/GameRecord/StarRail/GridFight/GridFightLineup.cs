using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightLineup
{

    [JsonPropertyName("front_roles")]
    public List<GridFightRole> FrontRoles { get; set; } = new();


    [JsonPropertyName("back_roles")]
    public List<GridFightRole> BackRoles { get; set; } = new();


    [JsonPropertyName("trait_list")]
    public List<GridFightTrait> TraitList { get; set; } = new();


    [JsonPropertyName("augment_list")]
    public List<GridFightAugment> AugmentList { get; set; } = new();


    [JsonPropertyName("portal_list")]
    public List<GridFightPortal> PortalList { get; set; } = new();


    [JsonPropertyName("spot_light_list")]
    public List<GridFightSpotLight> SpotLightList { get; set; } = new();


    [JsonPropertyName("damage_list")]
    public List<GridFightDamage> DamageList { get; set; } = new();


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

public class GridFightDivision
{

    [JsonPropertyName("level")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int Level { get; set; }


    [JsonPropertyName("name_with_num")]
    public string NameWithNum { get; set; } = "";


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    /// <summary>
    /// 是否为晋级赛
    /// </summary>
    [JsonPropertyName("is_promotion")]
    public bool IsPromotion { get; set; }


    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("icon_with_bg")]
    public string IconWithBackground { get; set; } = "";


    /// <summary>
    /// 段位，例如 <c>A5</c>
    /// </summary>
    [JsonIgnore]
    public string RankText => Level > 0 ? $"A{Level - 1}" : "";


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

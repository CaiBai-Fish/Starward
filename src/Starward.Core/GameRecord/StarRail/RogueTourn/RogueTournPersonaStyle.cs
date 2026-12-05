using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournPersonaStyle
{

    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";


    [JsonPropertyName("title")]
    public string Title { get; set; } = "";


    [JsonPropertyName("style_level")]
    [JsonConverter(typeof(FlexibleInt32JsonConverter))]
    public int StyleLevel { get; set; }


    [JsonPropertyName("desc")]
    public string Desc { get; set; } = "";


    /// <summary>
    /// 去除接口文本中的富文本标记，供 XAML 直接显示
    /// </summary>
    [JsonIgnore]
    public string Description => Regex.Replace(Desc ?? "", "<[^>]*>", "").Replace("&nbsp;", " ");


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

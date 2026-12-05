using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.RogueTourn;

public class RogueTournRecord
{

    [JsonPropertyName("finish_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime FinishTime { get; set; }


    [JsonPropertyName("common_info_v2")]
    public RogueTournCommonInfoV2? CommonInfoV2 { get; set; }


    /// <summary>
    /// 探索队伍
    /// </summary>
    [JsonPropertyName("final_lineup")]
    public List<RogueTournAvatar> FinalLineup { get; set; } = new();


    /// <summary>
    /// 面具
    /// </summary>
    [JsonPropertyName("persona_style")]
    public RogueTournPersonaStyle? PersonaStyle { get; set; }


    /// <summary>
    /// 加权奇物
    /// </summary>
    [JsonPropertyName("hex_miracles")]
    public List<RogueTournMiracle> HexMiracles { get; set; } = new();


    /// <summary>
    /// 已展开方程
    /// </summary>
    [JsonPropertyName("formula_list")]
    public List<RogueTournFormula> FormulaList { get; set; } = new();


    /// <summary>
    /// 获得的祝福，按命途分组
    /// </summary>
    [JsonPropertyName("buffs")]
    public List<RogueTournBuffGroup> Buffs { get; set; } = new();


    /// <summary>
    /// 获得的奇物
    /// </summary>
    [JsonPropertyName("miracles")]
    public List<RogueTournMiracle> Miracles { get; set; } = new();


    /// <summary>
    /// 沿途站点
    /// </summary>
    [JsonPropertyName("room_card_list")]
    public List<RogueTournRoomCard> RoomCardList { get; set; } = new();


    [JsonIgnore]
    public string StarLevelText => CommonInfoV2 is { Level: > 0 } info ? $"X{info.Level}" : "";


    [JsonIgnore]
    public int BuffCount => Buffs?.Sum(x => x.Items?.Count ?? 0) ?? 0;


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

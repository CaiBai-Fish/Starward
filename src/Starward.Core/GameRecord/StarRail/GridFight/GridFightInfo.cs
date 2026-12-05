using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.StarRail.GridFight;

/// <summary>
/// 货币战争战绩，对应米游社 <c>game_record/app/hkrpg/api/grid_fight</c> 接口。
/// </summary>
public class GridFightInfo
{

    [JsonPropertyName("role")]
    public GridFightRoleInfo? Role { get; set; }


    [JsonPropertyName("grid_fight_brief")]
    public GridFightBrief Brief { get; set; } = new();


    [JsonPropertyName("grid_fight_archive_list")]
    public List<GridFightArchive> Archives { get; set; } = new();


    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }

}

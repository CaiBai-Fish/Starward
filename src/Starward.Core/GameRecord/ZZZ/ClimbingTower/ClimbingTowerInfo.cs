using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.ClimbingTower;

/// <summary>
/// 绝区零「拟真鏖战试炼」战绩（climbing_tower_detail）。接口同时返回 S1 至 S4 几个赛季的数据，
/// 其中 S3/S4 拆分了 layer_info 与 mvp_info，此处统一用同一类型兼容两代字段。
/// </summary>
public class ClimbingTowerInfo
{
    [JsonPropertyName("climbing_tower_s1")]
    public ClimbingTowerSeasonInfo? S1 { get; set; }

    [JsonPropertyName("climbing_tower_s2")]
    public ClimbingTowerSeasonInfo? S2 { get; set; }

    [JsonPropertyName("climbing_tower_s3")]
    public ClimbingTowerSeasonInfo? S3 { get; set; }

    [JsonPropertyName("climbing_tower_s4")]
    public ClimbingTowerSeasonInfo? S4 { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class ClimbingTowerSeasonInfo
{
    /// <summary>S1/S2 顶层层数。</summary>
    [JsonPropertyName("climbing_tower_layer")]
    public int ClimbingTowerLayer { get; set; }

    /// <summary>S1/S2 顶层勋章图标。</summary>
    [JsonPropertyName("medal_icon")]
    public string? MedalIcon { get; set; }

    [JsonPropertyName("layer_info")]
    public ClimbingTowerLayerInfo? LayerInfo { get; set; }

    [JsonPropertyName("mvp_info")]
    public ClimbingTowerMvpInfo? MvpInfo { get; set; }

    [JsonPropertyName("display_avatar_rank_list")]
    public List<ClimbingTowerAvatar>? DisplayAvatarRankList { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class ClimbingTowerLayerInfo
{
    [JsonPropertyName("climbing_tower_layer")]
    public int ClimbingTowerLayer { get; set; }

    [JsonPropertyName("total_score")]
    public long TotalScore { get; set; }

    [JsonPropertyName("medal_icon")]
    public string? MedalIcon { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class ClimbingTowerMvpInfo
{
    [JsonPropertyName("floor_mvp_num")]
    public int FloorMvpNum { get; set; }

    [JsonPropertyName("rank_percent")]
    public int RankPercent { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class ClimbingTowerAvatar
{
    [JsonPropertyName("avatar_id")]
    public int AvatarId { get; set; }

    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("rarity")]
    public string Rarity { get; set; } = "";

    [JsonPropertyName("rank_percent")]
    public int RankPercent { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("display_rank")]
    public bool DisplayRank { get; set; }

    [JsonPropertyName("selected")]
    public bool Selected { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}
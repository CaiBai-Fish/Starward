using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.DeduceV2;

/// <summary>
/// 绝区零「启幕编演」当期摘要（void_front_battle_period_abstract_info_v2）。
/// </summary>
public class DeduceV2AbstractInfo
{
    [JsonPropertyName("session_id")]
    public int SessionId { get; set; }

    [JsonPropertyName("has_detail_record")]
    public bool HasDetailRecord { get; set; }

    [JsonPropertyName("start_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime StartTime { get; set; }

    [JsonPropertyName("end_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime EndTime { get; set; }

    [JsonPropertyName("refresh_time")]
    public long RefreshTime { get; set; }

    [JsonPropertyName("end_ts_over_42_days")]
    public bool EndTsOver42Days { get; set; }

    [JsonPropertyName("total_score")]
    public int TotalScore { get; set; }

    /// <summary>以 0.01% 为单位的全服排名。</summary>
    [JsonPropertyName("rank_percent")]
    public int RankPercent { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


/// <summary>
/// 绝区零「启幕编演」详情（void_front_battle_period_detail_v2）。
/// </summary>
public class DeduceV2DetailInfo
{
    [JsonPropertyName("season_id")]
    public int SeasonId { get; set; }

    [JsonPropertyName("has_detail_record")]
    public bool HasDetailRecord { get; set; }

    [JsonPropertyName("start_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime StartTime { get; set; }

    [JsonPropertyName("end_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime EndTime { get; set; }

    [JsonPropertyName("refresh_time")]
    public long RefreshTime { get; set; }

    [JsonPropertyName("end_ts_over_42_days")]
    public bool EndTsOver42Days { get; set; }

    [JsonPropertyName("total_score")]
    public int TotalScore { get; set; }

    [JsonPropertyName("rank_percent")]
    public int RankPercent { get; set; }

    [JsonPropertyName("record_list")]
    public List<DeduceV2Record> RecordList { get; set; } = [];

    [JsonPropertyName("nick_name")]
    public string? NickName { get; set; }

    [JsonPropertyName("avatar_icon")]
    public string? AvatarIcon { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class DeduceV2Record
{
    [JsonPropertyName("commission_id")]
    public int CommissionId { get; set; }

    [JsonPropertyName("room_name")]
    public string RoomName { get; set; } = "";

    [JsonPropertyName("boss_id")]
    public int BossId { get; set; }

    [JsonPropertyName("boss_icon")]
    public string? BossIcon { get; set; }

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("challenge_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime ChallengeTime { get; set; }

    [JsonPropertyName("team1")]
    public List<DeduceV2Agent> Team1 { get; set; } = [];

    [JsonPropertyName("team2")]
    public List<DeduceV2Agent> Team2 { get; set; } = [];

    [JsonPropertyName("bond_list")]
    public List<DeduceV2Bond> BondList { get; set; } = [];

    [JsonPropertyName("score_rarity")]
    public string? ScoreRarity { get; set; }

    [JsonPropertyName("chapter_id")]
    public int ChapterId { get; set; }

    [JsonPropertyName("chapter_name")]
    public string? ChapterName { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class DeduceV2Agent
{
    [JsonPropertyName("avatar_icon")]
    public string? AvatarIcon { get; set; }

    [JsonPropertyName("role_square_url")]
    public string? RoleSquareUrl { get; set; }

    [JsonPropertyName("rarity")]
    public string? Rarity { get; set; }

    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonIgnore]
    public string IconUrl => string.IsNullOrWhiteSpace(AvatarIcon) ? RoleSquareUrl ?? "" : AvatarIcon;

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class DeduceV2Bond
{
    [JsonPropertyName("bond_id")]
    public int BondId { get; set; }

    [JsonPropertyName("bond_icon")]
    public string? BondIcon { get; set; }

    [JsonPropertyName("bond_rarity")]
    public int BondRarity { get; set; }

    [JsonPropertyName("valid_avatar_num")]
    public int ValidAvatarNum { get; set; }

    [JsonPropertyName("bond_name")]
    public string? BondName { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}
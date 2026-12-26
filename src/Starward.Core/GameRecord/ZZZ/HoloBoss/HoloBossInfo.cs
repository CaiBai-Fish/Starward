using Starward.Core.JsonConverter;
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.ZZZ.HoloBoss;

/// <summary>
/// 绝区零「拟境湮灭战」战绩（holo_boss_detail）。
/// </summary>
public class HoloBossInfo
{
    [JsonPropertyName("start_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime StartTime { get; set; }

    [JsonPropertyName("end_time")]
    [JsonConverter(typeof(DateTimeObjectJsonConverter))]
    public DateTime EndTime { get; set; }

    [JsonPropertyName("list")]
    public List<HoloBossNode> List { get; set; } = [];

    [JsonPropertyName("unlock")]
    public bool Unlock { get; set; }

    [JsonPropertyName("refresh_time")]
    public long RefreshTime { get; set; }

    [JsonPropertyName("end_ts_over_42_days")]
    public bool EndTsOver42Days { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class HoloBossNode
{
    /// <summary>以 0.01% 为单位的全服排名，0 表示没有排名。</summary>
    [JsonPropertyName("rank")]
    public int Rank { get; set; }

    [JsonPropertyName("star")]
    public int Star { get; set; }

    [JsonPropertyName("challenge_time")]
    public HoloBossChallengeTime? ChallengeTime { get; set; }

    [JsonPropertyName("boss")]
    public HoloBoss Boss { get; set; } = new();

    [JsonPropertyName("avatar_list")]
    public List<ZZZAvatar> AvatarList { get; set; } = [];

    [JsonIgnore]
    public bool HasRecord => Star > 0 || ChallengeTime?.HasValue == true || AvatarList?.Count > 0;

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class HoloBoss
{
    [JsonPropertyName("icon")]
    public string Icon { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("medal")]
    public HoloBossMedal Medal { get; set; } = new();
}


public class HoloBossMedal
{
    [JsonPropertyName("medal_icon")]
    public string MedalIcon { get; set; } = "";

    [JsonPropertyName("medal_id")]
    public int MedalId { get; set; }

    [JsonPropertyName("is_no_injured")]
    public bool IsNoInjured { get; set; }
}


/// <summary>
/// 拟境湮灭战的通关时长，接口返回 year/month/day/hour/minute/second 对象。
/// </summary>
public class HoloBossChallengeTime
{
    [JsonPropertyName("year")]
    public int Year { get; set; }

    [JsonPropertyName("month")]
    public int Month { get; set; }

    [JsonPropertyName("day")]
    public int Day { get; set; }

    [JsonPropertyName("hour")]
    public int Hour { get; set; }

    [JsonPropertyName("minute")]
    public int Minute { get; set; }

    [JsonPropertyName("second")]
    public int Second { get; set; }

    [JsonIgnore]
    public bool HasValue => Hour > 0 || Minute > 0 || Second > 0;

    [JsonIgnore]
    public TimeSpan Duration => new(Hour, Minute, Second);
}
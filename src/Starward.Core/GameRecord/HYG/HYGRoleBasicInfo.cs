using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.HYG;

/// <summary>
/// 星布谷地角色基本信息
/// </summary>
public class HYGRoleBasicInfo
{

    [JsonPropertyName("avatar")]
    public string Avatar { get; set; }


    [JsonPropertyName("nickname")]
    public string Nickname { get; set; }


    [JsonPropertyName("region")]
    public string Region { get; set; }


    [JsonPropertyName("level")]
    public int Level { get; set; }


    [JsonPropertyName("galaxy_type")]
    public int GalaxyType { get; set; }


    [JsonPropertyName("galaxy_name")]
    public string GalaxyName { get; set; }


    [JsonPropertyName("main_land_name")]
    public string MainLandName { get; set; }


    [JsonPropertyName("cumulative_login_days")]
    public int CumulativeLoginDays { get; set; }


    [JsonPropertyName("planet_tree_level")]
    public int PlanetTreeLevel { get; set; }


    [JsonPropertyName("avatar_id")]
    public int AvatarId { get; set; }


    [JsonPropertyName("is_online")]
    public bool IsOnline { get; set; }


    [JsonPropertyName("register_time")]
    public string RegisterTime { get; set; }


    [JsonPropertyName("last_login_time")]
    public string LastLoginTime { get; set; }


    [JsonIgnore]
    public DateTimeOffset? RegisterTimeValue => ParseTime(RegisterTime);


    [JsonIgnore]
    public DateTimeOffset? LastLoginTimeValue => ParseTime(LastLoginTime);


    private static DateTimeOffset? ParseTime(string? value)
    {
        if (long.TryParse(value, out long unixTime) && unixTime > 0)
        {
            return DateTimeOffset.FromUnixTimeSeconds(unixTime).ToLocalTime();
        }
        return null;
    }

}

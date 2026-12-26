using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.BH3;

/// <summary>崩坏3往世乐土战绩（godWar）。</summary>
public class BH3GodWarInfo
{
    [JsonPropertyName("records")]
    public List<BH3GodWarRecord> Records { get; set; } = [];

    [JsonPropertyName("collections")]
    public List<BH3GodWarCollection> Collections { get; set; } = [];

    [JsonPropertyName("summary")]
    public BH3GodWarSummary Summary { get; set; } = new();

    [JsonPropertyName("avatar_transcript")]
    public List<BH3GodWarAvatarTranscript> AvatarTranscript { get; set; } = [];

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3GodWarRecord
{
    [JsonPropertyName("main_avatar")]
    public BH3Avatar MainAvatar { get; set; } = new();

    [JsonPropertyName("support_avatars")]
    public List<BH3Avatar> SupportAvatars { get; set; } = [];

    [JsonPropertyName("elf")]
    public BH3Elf? Elf { get; set; }

    [JsonPropertyName("punish_level")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int PunishLevel { get; set; }

    [JsonPropertyName("score")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Score { get; set; }

    [JsonPropertyName("settle_time_second")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long SettleTimeSecond { get; set; }

    [JsonPropertyName("cost_time")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int CostTime { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3GodWarCollection
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("collected_number")]
    public int CollectedNumber { get; set; }

    [JsonPropertyName("total_number")]
    public int TotalNumber { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3GodWarSummary
{
    [JsonPropertyName("max_level_avatar_number")]
    public int MaxLevelAvatarNumber { get; set; }

    [JsonPropertyName("max_support_point")]
    public int MaxSupportPoint { get; set; }

    [JsonPropertyName("extra_item_number")]
    public int ExtraItemNumber { get; set; }

    [JsonPropertyName("max_punish_level")]
    public int MaxPunishLevel { get; set; }

    [JsonPropertyName("max_challenge_score")]
    public int MaxChallengeScore { get; set; }

    [JsonPropertyName("avatar_numbers")]
    public int AvatarNumbers { get; set; }

    [JsonPropertyName("max_challenge_level")]
    public int MaxChallengeLevel { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3GodWarAvatarTranscript
{
    [JsonPropertyName("avatar")]
    public BH3Avatar Avatar { get; set; } = new();

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("challenge_success_times")]
    public int ChallengeSuccessTimes { get; set; }

    [JsonPropertyName("max_challenge_score")]
    public int MaxChallengeScore { get; set; }

    [JsonPropertyName("max_punish_level")]
    public int MaxPunishLevel { get; set; }

    [JsonPropertyName("max_challenge_level")]
    public int MaxChallengeLevel { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}
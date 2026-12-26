using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.BH3;

/// <summary>崩坏3战绩接口中的女武神装甲条目。</summary>
public class BH3Avatar
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("star")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Star { get; set; }

    [JsonPropertyName("attribute_id")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int AttributeId { get; set; }

    [JsonPropertyName("avatar_background_path")]
    public string? AvatarBackgroundPath { get; set; }

    [JsonPropertyName("attribute_background_path")]
    public string? AttributeBackgroundPath { get; set; }

    [JsonPropertyName("icon_path")]
    public string? IconPath { get; set; }

    [JsonPropertyName("background_path")]
    public string? BackgroundPath { get; set; }

    [JsonPropertyName("large_background_path")]
    public string? LargeBackgroundPath { get; set; }

    [JsonPropertyName("sec_part_icon")]
    public string? SecPartIcon { get; set; }

    [JsonPropertyName("level")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Level { get; set; }

    [JsonPropertyName("wiki_url")]
    public string? WikiUrl { get; set; }

    [JsonIgnore]
    public string ImageUrl => !string.IsNullOrWhiteSpace(LargeBackgroundPath) ? LargeBackgroundPath : (!string.IsNullOrWhiteSpace(BackgroundPath) ? BackgroundPath : IconPath ?? "");

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3Boss
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("avatar")]
    public string Avatar { get; set; } = "";

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3Elf
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("avatar")]
    public string Avatar { get; set; } = "";

    [JsonPropertyName("rarity")]
    public int Rarity { get; set; }

    [JsonPropertyName("star")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Star { get; set; }

    [JsonPropertyName("is_collaborator")]
    public bool IsCollaborator { get; set; }

    [JsonPropertyName("collaborator")]
    public int Collaborator { get; set; }

    [JsonIgnore]
    public bool HasAvatar => !string.IsNullOrWhiteSpace(Avatar);

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.BH3;

/// <summary>崩坏3超弦空间战绩（newAbyssReport）。</summary>
public class BH3NewAbyssInfo
{
    [JsonPropertyName("reports")]
    public List<BH3NewAbyssReport> Reports { get; set; } = [];

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3NewAbyssReport
{
    [JsonPropertyName("score")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Score { get; set; }

    [JsonPropertyName("updated_time_second")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long UpdatedTimeSecond { get; set; }

    [JsonPropertyName("boss")]
    public BH3Boss Boss { get; set; } = new();

    [JsonPropertyName("lineup")]
    public List<BH3Avatar> Lineup { get; set; } = [];

    [JsonPropertyName("rank")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Rank { get; set; }

    [JsonPropertyName("settled_cup_number")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int SettledCupNumber { get; set; }

    [JsonPropertyName("cup_number")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int CupNumber { get; set; }

    [JsonPropertyName("elf")]
    public BH3Elf? Elf { get; set; }

    /// <summary>当前段位等级，1 禁忌 … 9 寂灭。</summary>
    [JsonPropertyName("level")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Level { get; set; }

    /// <summary>结算后的段位等级。</summary>
    [JsonPropertyName("settled_level")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int SettledLevel { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}
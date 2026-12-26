using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.BH3;

/// <summary>崩坏3记忆战场战绩（battleFieldReport）。</summary>
public class BH3BattleFieldInfo
{
    [JsonPropertyName("reports")]
    public List<BH3BattleFieldReport> Reports { get; set; } = [];

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3BattleFieldReport
{
    [JsonPropertyName("score")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Score { get; set; }

    [JsonPropertyName("rank")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Rank { get; set; }

    [JsonPropertyName("ranking_percentage")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal RankingPercentage { get; set; }

    [JsonPropertyName("area")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Area { get; set; }

    [JsonPropertyName("battle_infos")]
    public List<BH3BattleFieldNode> BattleInfos { get; set; } = [];

    [JsonPropertyName("time_second")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long TimeSecond { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}


public class BH3BattleFieldNode
{
    [JsonPropertyName("elf")]
    public BH3Elf? Elf { get; set; }

    [JsonPropertyName("lineup")]
    public List<BH3Avatar> Lineup { get; set; } = [];

    [JsonPropertyName("boss")]
    public BH3Boss Boss { get; set; } = new();

    [JsonPropertyName("score")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Score { get; set; }

    [JsonExtensionData]
    public Dictionary<string, object>? ExtensionData { get; set; }
}
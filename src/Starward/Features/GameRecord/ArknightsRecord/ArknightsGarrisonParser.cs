using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Starward.Features.GameRecord.ArknightsRecord;


internal sealed class ArknightsGarrisonResourceInfo
{
    public string VersionId { get; set; } = "";

    public string ActivityId { get; set; } = "";

    public string SeasonName { get; set; } = "";

    public string StartTime { get; set; } = "";

    public string EndTime { get; set; } = "";

    public Dictionary<string, ArknightsGarrisonBandMeta> Bands { get; } = [];

    public Dictionary<string, ArknightsGarrisonBondMeta> Bonds { get; } = [];

    public Dictionary<string, ArknightsGarrisonEquipMeta> Equips { get; } = [];

    public Dictionary<string, ArknightsGarrisonChessMeta> Chess { get; } = [];

    public Dictionary<string, ArknightsGarrisonAbilityMeta> Abilities { get; } = [];

    public Dictionary<string, ArknightsGarrisonTitleMeta> Titles { get; } = [];

    public Dictionary<string, ArknightsGarrisonBossMeta> Bosses { get; } = [];
}


internal sealed class ArknightsGarrisonBandMeta
{
    public string Name { get; set; } = "";

    public string EffectName { get; set; } = "";

    public string Desc { get; set; } = "";
}


internal sealed class ArknightsGarrisonBondMeta
{
    public string Name { get; set; } = "";

    public string Desc { get; set; } = "";

    public int ActiveCount { get; set; }
}


internal sealed class ArknightsGarrisonEquipMeta
{
    public string Name { get; set; } = "";

    public string Desc { get; set; } = "";

    public bool IsUpgraded { get; set; }
}


internal sealed class ArknightsGarrisonChessMeta
{
    public string Id { get; set; } = "";

    public string GoldenChessId { get; set; } = "";

    public string CharId { get; set; } = "";

    public string CharName { get; set; } = "";

    public int ChessLevel { get; set; }

    public int CharLevel { get; set; }

    public int EvolvePhase { get; set; }

    public string CharProfession { get; set; } = "";

    public List<string> GarrisonIds { get; set; } = [];
}


internal sealed class ArknightsGarrisonAbilityMeta
{
    public string EventTypeDesc { get; set; } = "";

    public string Description { get; set; } = "";
}


internal sealed class ArknightsGarrisonTitleMeta
{
    public string Name { get; set; } = "";
}


internal sealed class ArknightsGarrisonBossMeta
{
    public string EnemyId { get; set; } = "";

    public string HandbookEnemyId { get; set; } = "";
}


/// <summary>
/// 解析森空岛卫戍协议接口返回的赛季资源、职业生涯与对局记录。
/// </summary>
internal static class ArknightsGarrisonParser
{
    private static readonly Regex OfficialTagRegex = new(@"<@[^>]*>|</>|</?(?:color|size|font|sprite)(?:=[^>]*)?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Dictionary<string, string> BossNames = new()
    {
        ["enemy_1521_dslily"] = "盐风主教昆图斯",
        ["enemy_1559_vtlionk"] = "阿利斯泰尔，帝国余晖",
        ["enemy_2054_smdeer"] = "“萨米的意志”",
        ["enemy_2124_dyjsfg"] = "矩兽",
        ["enemy_9013_acstmk"] = "假想敌：胄",
        ["enemy_9013_acstmk_2"] = "假想敌：胄",
        ["enemy_9017_achunt"] = "假想敌：铳",
        ["enemy_9017_achunt_2"] = "假想敌：铳",
        ["enemy_9021_acduml"] = "假想敌：管",
        ["enemy_9021_acduml_2"] = "假想敌：管",
        ["enemy_9029_acfnc"] = "假想敌：械",
        ["enemy_9035_acspider"] = "假想敌：茧",
        ["enemy_9037_aceel"] = "假想敌：鳍",
    };

    private static readonly Dictionary<string, string> TitleTypeLabels = new()
    {
        ["COIN"] = "资金管理",
        ["KILL"] = "补救能力",
        ["DAMAGE"] = "领袖挑战",
        ["BOND"] = "盟约理解",
        ["CHAR"] = "人力调度",
        ["EQUIP"] = "装备活用",
    };


    public static string CleanText(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "";
        }
        string text = OfficialTagRegex.Replace(value.Replace("\\n", "\n"), "");
        text = text.Replace("<", "〈").Replace(">", "〉");
        return text.Trim();
    }


    public static string GetProfessionLabel(string profession)
    {
        return profession switch
        {
            "TANK" => "重装",
            "PIONEER" => "先锋",
            "WARRIOR" => "近卫",
            "SNIPER" => "狙击",
            "CASTER" => "术师",
            "MEDIC" => "医疗",
            "SUPPORT" => "辅助",
            "SPECIAL" => "特种",
            _ => profession,
        };
    }


    public static string GetModeLabel(string modeType)
    {
        return modeType switch
        {
            "SINGLE" => "单人模拟",
            "MULTI" => "联合模拟",
            "LOCAL" => "教学模拟",
            _ => CleanText(modeType),
        };
    }


    public static string GetDifficultyLabel(string modeType, string difficulty)
    {
        if (string.IsNullOrWhiteSpace(difficulty))
        {
            return "";
        }
        if (difficulty is "FAST")
        {
            return "极速模拟";
        }
        if (difficulty is "TRAINING")
        {
            return "入门协议";
        }
        if (modeType == "SINGLE")
        {
            return difficulty switch
            {
                "FUNNY" => "规程等级 1–4",
                "NORMAL" => "规程等级 5–8",
                "HARD" => "规程等级 9–14",
                "ABYSS" => "规程等级 15–20",
                _ => difficulty,
            };
        }
        return difficulty switch
        {
            "FUNNY" => "标准模拟",
            "NORMAL" => "险境模拟",
            "HARD" => "绝境模拟",
            "ABYSS" => "终极模拟",
            _ => difficulty,
        };
    }


    public static List<ArknightsGarrisonResourceInfo> ParseResources(JsonElement root)
    {
        List<ArknightsGarrisonResourceInfo> list = [];
        if (!root.TryGetProperty("data", out JsonElement data)
            || data.ValueKind is not JsonValueKind.Object
            || !data.TryGetProperty("resources", out JsonElement resources)
            || resources.ValueKind is not JsonValueKind.Array)
        {
            return list;
        }
        foreach (JsonElement item in resources.EnumerateArray())
        {
            if (item.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }
            JsonElement version = GetObject(item, "versionInfo");
            ArknightsGarrisonResourceInfo info = new()
            {
                VersionId = GetString(version, "versionId"),
                ActivityId = GetString(version, "activityId"),
                SeasonName = CleanText(GetString(version, "seasonName")),
                StartTime = GetString(version, "startTime"),
                EndTime = GetString(version, "endTime"),
            };
            FillMap(GetObject(item, "bandInfo"), info.Bands, (id, element) => new ArknightsGarrisonBandMeta
            {
                Name = CleanText(GetString(element, "name")),
                EffectName = CleanText(GetString(element, "effectName")),
                Desc = CleanText(GetString(element, "desc")),
            });
            FillMap(GetObject(item, "bondInfo"), info.Bonds, (id, element) => new ArknightsGarrisonBondMeta
            {
                Name = CleanText(GetString(element, "name")),
                Desc = CleanText(GetString(element, "desc")),
                ActiveCount = GetInt32(element, "activeCount"),
            });
            FillMap(GetObject(item, "equipInfo"), info.Equips, (id, element) => new ArknightsGarrisonEquipMeta
            {
                Name = CleanText(GetString(element, "name")),
                Desc = CleanText(GetString(element, "desc")),
                IsUpgraded = GetBool(element, "isUpgraded"),
            });
            FillMap(GetObject(item, "chessInfo"), info.Chess, (id, element) => new ArknightsGarrisonChessMeta
            {
                Id = GetString(element, "id", id),
                GoldenChessId = GetString(element, "goldenChessId"),
                CharId = GetString(element, "charId"),
                CharName = CleanText(GetString(element, "charName")),
                ChessLevel = GetInt32(element, "chessLevel"),
                CharLevel = GetInt32(element, "charLevel"),
                EvolvePhase = GetInt32(element, "evolvePhase"),
                CharProfession = GetString(element, "charProfession"),
                GarrisonIds = ReadStringArray(element, "garrisonIds"),
            });
            FillMap(GetObject(item, "garrisonInfo"), info.Abilities, (id, element) => new ArknightsGarrisonAbilityMeta
            {
                EventTypeDesc = CleanText(GetString(element, "eventTypeDesc")),
                Description = CleanText(GetString(element, "description")),
            });
            FillMap(GetObject(item, "titleInfo"), info.Titles, (id, element) => new ArknightsGarrisonTitleMeta
            {
                Name = CleanText(GetString(element, "name")),
            });
            FillMap(GetObject(item, "bossInfo"), info.Bosses, (id, element) => new ArknightsGarrisonBossMeta
            {
                EnemyId = GetString(element, "enemyId"),
                HandbookEnemyId = GetString(element, "handbookEnemyId"),
            });
            list.Add(info);
        }
        return list;
    }


    public static JsonDocument DecodeInfoData(JsonElement root)
    {
        if (!root.TryGetProperty("data", out JsonElement data) || data.ValueKind is not JsonValueKind.Object)
        {
            throw new InvalidOperationException("森空岛未返回卫戍协议数据。");
        }
        if (data.TryGetProperty("content", out JsonElement contentElement) && contentElement.ValueKind is JsonValueKind.String)
        {
            string content = contentElement.GetString() ?? "";
            if (!string.IsNullOrWhiteSpace(content))
            {
                string json = Encoding.UTF8.GetString(Convert.FromBase64String(content));
                return JsonDocument.Parse(json);
            }
        }
        return JsonDocument.Parse(data.GetRawText());
    }


    public static void ParseCareer(JsonElement career, List<ArknightsGarrisonResourceInfo> resources, ArknightsGarrisonRecord garrison)
    {
        if (career.ValueKind is not JsonValueKind.Object)
        {
            return;
        }
        ArknightsGarrisonResourceInfo resource = resources.Count > 0 ? resources[0] : new ArknightsGarrisonResourceInfo();
        JsonElement medal = GetObject(career, "medal");
        JsonElement bp = GetObject(career, "bp");
        ArknightsGarrisonCareer result = new()
        {
            MedalCurrent = GetInt32(medal, "current"),
            MedalTotal = GetInt32(medal, "count"),
            BpCurrent = GetInt32(bp, "current"),
            BpTotal = GetInt32(bp, "count"),
            BpPercent = GetInt32(career, "bpPercent"),
            BestMode = CleanText(GetString(career, "mode")),
            BestDifficulty = CleanText(GetString(career, "modeDifficulty")),
            TotalSingleBattleCnt = GetInt32(career, "totalSingleBattleCnt"),
            TotalSingleBattleWinCnt = GetInt32(career, "totalSingleBattleWinCnt"),
            TotalSingleBattleHardWinCnt = GetInt32(career, "totalSingleBattleHardWinCnt"),
            TotalMultiBattleCnt = GetInt32(career, "totalMultiBattleCnt"),
            TotalMultiBattleWinCnt = GetInt32(career, "totalMultiBattleWinCnt"),
            TotalMultiBattleHardWinCnt = GetInt32(career, "totalMultiBattleHardWinCnt"),
            TotalTrophyCnt = GetInt32(career, "totalTrophyCnt"),
            TotalBeLikeCnt = GetInt32(career, "totalBeLikeCnt"),
        };
        for (int index = 1; index <= 3; index++)
        {
            string bondId = GetString(career, $"top{index}ActivateBondId");
            if (!string.IsNullOrWhiteSpace(bondId))
            {
                resource.Bonds.TryGetValue(bondId, out ArknightsGarrisonBondMeta? bond);
                result.TopBonds.Add(new ArknightsGarrisonNameCount
                {
                    Id = bondId,
                    Name = CleanText(bond is null || string.IsNullOrWhiteSpace(bond.Name) ? bondId : bond.Name),
                });
            }
            string bandId = GetString(career, $"top{index}BandUseId");
            if (!string.IsNullOrWhiteSpace(bandId))
            {
                resource.Bands.TryGetValue(bandId, out ArknightsGarrisonBandMeta? band);
                string bandName = band is null ? "" : (string.IsNullOrWhiteSpace(band.Name) ? band.EffectName : band.Name);
                result.TopBands.Add(new ArknightsGarrisonNameCount
                {
                    Id = bandId,
                    Name = CleanText(string.IsNullOrWhiteSpace(bandName) ? bandId : bandName),
                    Count = GetInt32(career, $"top{index}BandUseCnt"),
                });
            }
        }
        Dictionary<string, ArknightsGarrisonTitle> titles = [];
        AddCareerTitles(career, "normalTitles", false, resource, titles);
        AddCareerTitles(career, "specialTitles", true, resource, titles);
        JsonElement titleCounts = GetObject(career, "titleCntInfo");
        if (titleCounts.ValueKind is JsonValueKind.Object)
        {
            foreach (JsonProperty property in titleCounts.EnumerateObject())
            {
                if (!titles.TryGetValue(property.Name, out ArknightsGarrisonTitle? title))
                {
                    resource.Titles.TryGetValue(property.Name, out ArknightsGarrisonTitleMeta? meta);
                    title = new ArknightsGarrisonTitle
                    {
                        Id = property.Name,
                        Name = CleanText(meta?.Name ?? property.Name),
                        IsSpecial = property.Name is "comment_1" or "comment_4" or "comment_7" or "comment_10" or "comment_13" or "comment_16",
                    };
                    titles[property.Name] = title;
                }
                if (title.Count == 0)
                {
                    title.Count = GetInt32Value(property.Value);
                }
            }
        }
        result.Titles = titles.Values.OrderByDescending(x => x.Count).ThenBy(x => x.Name, StringComparer.Ordinal).ToList();
        JsonElement titleTypes = GetObject(career, "titleTypeCnt");
        if (titleTypes.ValueKind is JsonValueKind.Object)
        {
            foreach (JsonProperty property in titleTypes.EnumerateObject())
            {
                result.TitleTypes.Add(new ArknightsGarrisonTitleType
                {
                    Type = property.Name,
                    Label = TitleTypeLabels.GetValueOrDefault(property.Name, property.Name),
                    Count = GetInt32Value(property.Value),
                });
            }
        }
        if (career.TryGetProperty("specialBandIds", out JsonElement specialBandIds) && specialBandIds.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement element in specialBandIds.EnumerateArray())
            {
                string id = element.ValueKind is JsonValueKind.String ? element.GetString() ?? "" : element.GetRawText();
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }
                resource.Bands.TryGetValue(id, out ArknightsGarrisonBandMeta? band);
                string name = band is null ? "" : (string.IsNullOrWhiteSpace(band.Name) ? band.EffectName : band.Name);
                result.SpecialBandNames.Add(CleanText(string.IsNullOrWhiteSpace(name) ? id : name));
            }
        }
        if (career.TryGetProperty("bandBadges", out JsonElement bandBadges) && bandBadges.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement element in bandBadges.EnumerateArray())
            {
                string id = GetString(element, "id");
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }
                resource.Bands.TryGetValue(id, out ArknightsGarrisonBandMeta? band);
                string name = band is null ? "" : (string.IsNullOrWhiteSpace(band.Name) ? band.EffectName : band.Name);
                bool master = GetBool(element, "masterVictor");
                result.BandBadges.Add($"{CleanText(string.IsNullOrWhiteSpace(name) ? id : name)} · {(master ? "大师标识" : "胜利标识")}");
            }
        }
        garrison.Career = result;
    }


    private static void AddCareerTitles(JsonElement career, string propertyName, bool isSpecial,
        ArknightsGarrisonResourceInfo resource, Dictionary<string, ArknightsGarrisonTitle> titles)
    {
        if (!career.TryGetProperty(propertyName, out JsonElement entries) || entries.ValueKind is not JsonValueKind.Array)
        {
            return;
        }
        foreach (JsonElement entry in entries.EnumerateArray())
        {
            if (entry.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }
            string id = GetString(entry, "id");
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }
            string name = CleanText(GetString(entry, "name"));
            if (string.IsNullOrWhiteSpace(name))
            {
                resource.Titles.TryGetValue(id, out ArknightsGarrisonTitleMeta? meta);
                name = meta?.Name ?? id;
            }
            titles[id] = new ArknightsGarrisonTitle
            {
                Id = id,
                Name = name,
                Count = GetInt32(entry, "count"),
                Type = GetString(entry, "type"),
                IsSpecial = isSpecial,
            };
        }
    }


    public static void ParseHistory(JsonElement history, List<ArknightsGarrisonResourceInfo> resources, ArknightsGarrisonRecord garrison)
    {
        if (history.ValueKind is not JsonValueKind.Object)
        {
            return;
        }
        HashSet<string> favouriteIds = [];
        if (history.TryGetProperty("favourRecords", out JsonElement favourites) && favourites.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement entry in favourites.EnumerateArray())
            {
                string id = GetString(entry, "id");
                if (!string.IsNullOrWhiteSpace(id))
                {
                    favouriteIds.Add(id);
                }
            }
        }
        HashSet<string> seen = [];
        void AddRecords(string propertyName)
        {
            if (!history.TryGetProperty(propertyName, out JsonElement records) || records.ValueKind is not JsonValueKind.Array)
            {
                return;
            }
            foreach (JsonElement entry in records.EnumerateArray())
            {
                if (entry.ValueKind is not JsonValueKind.Object)
                {
                    continue;
                }
                string id = GetString(entry, "id");
                if (!string.IsNullOrWhiteSpace(id) && !seen.Add(id))
                {
                    continue;
                }
                garrison.Matches.Add(ParseMatch(entry, resources, !string.IsNullOrWhiteSpace(id) && favouriteIds.Contains(id)));
            }
        }
        AddRecords("records");
        AddRecords("favourRecords");
    }


    private static ArknightsGarrisonMatch ParseMatch(JsonElement item, List<ArknightsGarrisonResourceInfo> resources, bool isFavourite)
    {
        string id = GetString(item, "id");
        int completeState = GetInt32(item, "completeState");
        long gameStartTs = GetInt64(item, "gameStartTs");
        long gameEndTs = GetInt64(item, "gameEndTs");
        int? trophyBefore = GetNullableInt32(item, "trophyBefore");
        int? trophyAfter = GetNullableInt32(item, "trophyAfter");
        string bandId = GetString(item, "bandId");
        ArknightsGarrisonResourceInfo resource = FindResource(resources, GetString(item, "versionId"), GetString(item, "activityId"));
        ArknightsGarrisonMatch match = new()
        {
            Id = id,
            ModeType = GetString(item, "modeType"),
            Mode = CleanText(GetString(item, "mode")),
            ModeDifficulty = GetString(item, "modeDifficulty"),
            CompleteState = completeState,
            PassRound = GetInt32(item, "passRound"),
            GameStartTs = gameStartTs,
            GameEndTs = gameEndTs,
            TrophyBefore = trophyBefore,
            TrophyAfter = trophyAfter,
            CoinCost = GetInt32(item, "coinCost"),
            IsFavourite = isFavourite,
            BandId = bandId,
            KillCount = GetInt32(item, "killCnt"),
            Trophy = trophyAfter ?? 0,
            Completed = completeState == 1,
            Timestamp = gameEndTs > 0 ? gameEndTs : ParseTimestampFromId(id),
            TitleId = GetString(item, "title"),
        };
        if (!string.IsNullOrWhiteSpace(bandId) && resource.Bands.TryGetValue(bandId, out ArknightsGarrisonBandMeta? band))
        {
            match.BandName = CleanText(string.IsNullOrWhiteSpace(band.Name) ? band.EffectName : band.Name);
            match.BandEffectName = CleanText(band.EffectName);
            match.BandDesc = CleanText(band.Desc);
        }
        if (!string.IsNullOrWhiteSpace(match.TitleId) && resource.Titles.TryGetValue(match.TitleId, out ArknightsGarrisonTitleMeta? title))
        {
            match.TitleName = CleanText(title.Name);
        }
        if (string.IsNullOrWhiteSpace(match.TitleName))
        {
            match.TitleName = match.TitleId;
        }
        match.Events = ReadStringArray(item, "events").Select(CleanText).Where(x => x.Length > 0).ToList();
        ParseOperators(item, resource, match);
        ParseBonds(item, resource, match);
        ParseBosses(item, resource, match);
        return match;
    }


    private static void ParseOperators(JsonElement item, ArknightsGarrisonResourceInfo resource, ArknightsGarrisonMatch match)
    {
        if (!item.TryGetProperty("chessSquad", out JsonElement squad) || squad.ValueKind is not JsonValueKind.Array)
        {
            return;
        }
        foreach (JsonElement chess in squad.EnumerateArray())
        {
            if (chess.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }
            string charId = GetString(chess, "charId");
            string chessId = GetString(chess, "chessId");
            JsonElement info = GetObject(chess, "chessInfo");
            resource.Chess.TryGetValue(chessId, out ArknightsGarrisonChessMeta? meta);
            string name = CleanText(GetString(info, "charName"));
            if (string.IsNullOrWhiteSpace(name))
            {
                name = meta?.CharName ?? "";
            }
            if (string.IsNullOrWhiteSpace(charId))
            {
                charId = GetString(info, "charId");
            }
            if (string.IsNullOrWhiteSpace(charId))
            {
                charId = meta?.CharId ?? "";
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                name = string.IsNullOrWhiteSpace(charId) ? chessId : charId;
            }
            string infoId = GetString(info, "id");
            string goldenId = GetString(info, "goldenChessId");
            if (string.IsNullOrWhiteSpace(goldenId))
            {
                goldenId = meta?.GoldenChessId ?? "";
            }
            string currentId = !string.IsNullOrWhiteSpace(infoId) ? infoId : (!string.IsNullOrWhiteSpace(chessId) ? chessId : meta?.Id ?? "");
            bool isElite = !string.IsNullOrWhiteSpace(currentId) && !string.IsNullOrWhiteSpace(goldenId)
                ? currentId == goldenId
                : GetNullableInt32(chess, "mergeLevel") is >= 1;
            ArknightsGarrisonOperator op = new()
            {
                CharId = charId,
                ChessId = chessId,
                Name = name,
                Profession = GetString(info, "charProfession", meta?.CharProfession ?? ""),
                Tier = GetNullableInt32(info, "chessLevel") ?? meta?.ChessLevel ?? 0,
                Level = GetNullableInt32(info, "charLevel") ?? meta?.CharLevel ?? 0,
                EvolvePhase = GetNullableInt32(info, "evolvePhase") ?? meta?.EvolvePhase ?? 0,
                IsElite = isElite,
                SkillId = GetString(chess, "skillId"),
                ModuleId = GetString(chess, "moduleId"),
            };
            if (chess.TryGetProperty("equips", out JsonElement equips) && equips.ValueKind is JsonValueKind.Array)
            {
                foreach (JsonElement equip in equips.EnumerateArray())
                {
                    string equipId = GetString(equip, "equipId");
                    if (string.IsNullOrWhiteSpace(equipId))
                    {
                        continue;
                    }
                    resource.Equips.TryGetValue(equipId, out ArknightsGarrisonEquipMeta? equipMeta);
                    op.Equips.Add(new ArknightsGarrisonEquip
                    {
                        Id = equipId,
                        Name = equipMeta is null || string.IsNullOrWhiteSpace(equipMeta.Name) ? equipId : equipMeta.Name,
                        Desc = equipMeta?.Desc ?? "",
                        IsUpgraded = equipMeta?.IsUpgraded ?? false,
                    });
                }
            }
            List<string> abilityIds = ReadStringArray(info, "garrisonIds");
            if (abilityIds.Count == 0)
            {
                abilityIds = meta?.GarrisonIds ?? [];
            }
            foreach (string abilityId in abilityIds)
            {
                if (string.IsNullOrWhiteSpace(abilityId))
                {
                    continue;
                }
                resource.Abilities.TryGetValue(abilityId, out ArknightsGarrisonAbilityMeta? abilityMeta);
                string abilityName = abilityMeta?.EventTypeDesc ?? "";
                op.Abilities.Add(new ArknightsGarrisonAbility
                {
                    Id = abilityId,
                    Name = string.IsNullOrWhiteSpace(abilityName) ? abilityId : abilityName,
                    Desc = abilityMeta?.Description ?? "",
                });
            }
            match.Operators.Add(op);
        }
        match.Operators = match.Operators.OrderByDescending(x => x.Tier).ThenByDescending(x => x.EvolvePhase).ThenByDescending(x => x.Level).ToList();
    }


    private static void ParseBonds(JsonElement item, ArknightsGarrisonResourceInfo resource, ArknightsGarrisonMatch match)
    {
        if (!item.TryGetProperty("bondInfo", out JsonElement bonds) || bonds.ValueKind is not JsonValueKind.Array)
        {
            return;
        }
        foreach (JsonElement entry in bonds.EnumerateArray())
        {
            if (entry.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }
            string bondId = GetString(entry, "bondId");
            if (string.IsNullOrWhiteSpace(bondId))
            {
                continue;
            }
            resource.Bonds.TryGetValue(bondId, out ArknightsGarrisonBondMeta? meta);
            match.Bonds.Add(new ArknightsGarrisonBond
            {
                Id = bondId,
                Name = CleanText(string.IsNullOrWhiteSpace(meta?.Name) ? bondId : meta.Name),
                Desc = meta?.Desc ?? "",
                Layer = GetInt32(entry, "layer"),
                Active = GetInt32(entry, "activate") != 0,
            });
        }
        match.Bonds = match.Bonds.OrderByDescending(x => x.Active).ThenByDescending(x => x.Layer).ThenBy(x => x.Name, StringComparer.Ordinal).ToList();
    }


    private static void ParseBosses(JsonElement item, ArknightsGarrisonResourceInfo resource, ArknightsGarrisonMatch match)
    {
        if (!item.TryGetProperty("acBossInfo", out JsonElement bosses) || bosses.ValueKind is not JsonValueKind.Array)
        {
            return;
        }
        foreach (JsonElement entry in bosses.EnumerateArray())
        {
            if (entry.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }
            string bossId = GetString(entry, "bossId");
            if (string.IsNullOrWhiteSpace(bossId))
            {
                continue;
            }
            resource.Bosses.TryGetValue(bossId, out ArknightsGarrisonBossMeta? meta);
            string enemyId = CleanText(string.IsNullOrWhiteSpace(meta?.HandbookEnemyId) ? meta?.EnemyId ?? "" : meta.HandbookEnemyId);
            string name = BossNames.GetValueOrDefault(enemyId, string.IsNullOrWhiteSpace(enemyId) ? bossId : enemyId);
            match.Bosses.Add(new ArknightsGarrisonBoss
            {
                Id = bossId,
                Name = name,
                IsHidden = GetBool(entry, "isHidden"),
                IsKilled = GetBool(entry, "isKilled"),
            });
        }
    }


    private static ArknightsGarrisonResourceInfo FindResource(List<ArknightsGarrisonResourceInfo> resources, string versionId, string activityId)
    {
        if (resources.Count == 0)
        {
            return new ArknightsGarrisonResourceInfo();
        }
        if (!string.IsNullOrWhiteSpace(versionId))
        {
            ArknightsGarrisonResourceInfo? matched = resources.FirstOrDefault(x =>
                string.Equals(x.VersionId, versionId, StringComparison.Ordinal)
                && (string.IsNullOrWhiteSpace(activityId) || string.Equals(x.ActivityId, activityId, StringComparison.Ordinal)));
            if (matched is not null)
            {
                return matched;
            }
        }
        if (!string.IsNullOrWhiteSpace(activityId))
        {
            ArknightsGarrisonResourceInfo? matched = resources.FirstOrDefault(x => string.Equals(x.ActivityId, activityId, StringComparison.Ordinal));
            if (matched is not null)
            {
                return matched;
            }
        }
        return resources[0];
    }


    private static long ParseTimestampFromId(string id)
    {
        int dash = id.LastIndexOf('-');
        if (dash >= 0 && long.TryParse(id[(dash + 1)..], out long timestamp))
        {
            return timestamp;
        }
        return 0;
    }


    private static void FillMap<T>(JsonElement map, Dictionary<string, T> target, Func<string, JsonElement, T> factory)
    {
        if (map.ValueKind is not JsonValueKind.Object)
        {
            return;
        }
        foreach (JsonProperty property in map.EnumerateObject())
        {
            if (property.Value.ValueKind is JsonValueKind.Object)
            {
                target[property.Name] = factory(property.Name, property.Value);
            }
        }
    }


    private static JsonElement GetObject(JsonElement element, string name)
    {
        return element.ValueKind is JsonValueKind.Object
               && element.TryGetProperty(name, out JsonElement value)
               && value.ValueKind is JsonValueKind.Object
            ? value
            : default;
    }


    private static List<string> ReadStringArray(JsonElement element, string name)
    {
        List<string> list = [];
        if (element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out JsonElement array) && array.ValueKind is JsonValueKind.Array)
        {
            foreach (JsonElement item in array.EnumerateArray())
            {
                if (item.ValueKind is JsonValueKind.String)
                {
                    list.Add(item.GetString() ?? "");
                }
            }
        }
        return list;
    }


    private static string GetString(JsonElement element, string name, string defaultValue = "")
    {
        if (element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value))
        {
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString() ?? defaultValue,
                JsonValueKind.Number => value.GetRawText(),
                _ => defaultValue,
            };
        }
        return defaultValue;
    }


    private static int GetInt32Value(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Number && value.TryGetInt32(out int number))
        {
            return number;
        }
        if (value.ValueKind is JsonValueKind.String && int.TryParse(value.GetString(), out number))
        {
            return number;
        }
        return 0;
    }


    private static int GetInt32(JsonElement element, string name, int defaultValue = 0)
    {
        return element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value)
            ? GetInt32Value(value)
            : defaultValue;
    }


    private static int? GetNullableInt32(JsonElement element, string name)
    {
        if (element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value))
        {
            if (value.ValueKind is JsonValueKind.Number && value.TryGetInt32(out int number))
            {
                return number;
            }
            if (value.ValueKind is JsonValueKind.String && int.TryParse(value.GetString(), out number))
            {
                return number;
            }
        }
        return null;
    }


    private static long GetInt64(JsonElement element, string name)
    {
        if (element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value))
        {
            if (value.ValueKind is JsonValueKind.Number && value.TryGetInt64(out long number))
            {
                return number;
            }
            if (value.ValueKind is JsonValueKind.String && long.TryParse(value.GetString(), out number))
            {
                return number;
            }
        }
        return 0;
    }


    private static bool GetBool(JsonElement element, string name)
    {
        if (element.ValueKind is JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value))
        {
            return value.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.Number => value.TryGetInt32(out int number) && number != 0,
                JsonValueKind.String => bool.TryParse(value.GetString(), out bool flag) && flag || value.GetString() == "1",
                _ => false,
            };
        }
        return false;
    }
}

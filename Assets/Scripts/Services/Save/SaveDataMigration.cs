using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>저장 원본을 보존하면서 구버전 데이터를 한 단계씩 현재 저장 형식으로 변환한다.</summary>
internal static class SaveDataMigration
{
    private static readonly string[] _playerFields = { "currentAttackLevel", "currentAbilityLevel", "currentDropLevel" }; // 순서대로 ID 1~3이다.
    private static readonly string[] _spiritFields = { "currentSpritAttackPowerLevel", "currentSpritAttackIntervalLevel" }; // 기존 철자를 유지한 ID 1~2다.

    /// <summary>역대 최고층과 환생 기록을 포함한 진행을 복원하고 미지원 형식은 복구본으로 덮어쓰지 않는다.</summary>
    public static bool TryRead(string json, out SaveData data, out bool protectOriginal)
    {
        data = null;
        protectOriginal = false;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }
        try
        {
            // 시각 문자열이 변환 과정에서 다른 시간대나 표기로 바뀌지 않도록 한다.
            using var input = new StringReader(json);
            using var reader = new JsonTextReader(input) { DateParseHandling = DateParseHandling.None };
            JObject root = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read())
            {
                return false;
            }
            protectOriginal = true;
            int version = root["saveVersion"] == null ? 1 : ReadInteger(root["saveVersion"]);
            if (version < 1 || version > SaveData.CurrentVersion)
            {
                return false;
            }
            // 현재 형식 자체의 손상은 기존 임시 파일 및 백업 복구 절차를 허용한다.
            bool needsMigration = version < SaveData.CurrentVersion;
            protectOriginal = needsMigration;
            if (needsMigration)
            {
                if (!TryMigrateToCurrentVersion(root, version))
                {
                    return false;
                }
                json = root.ToString(Formatting.None);
            }

            if (root["currentStage"] == null || root["lastSaveTime"] == null ||
                !(root["currentScore"]?.Type is JTokenType.Float or JTokenType.Integer) ||
                root["currentScoreExponent"]?.Type != JTokenType.Integer ||
                root["deferredRewardStartUtcTicks"]?.Type != JTokenType.Integer ||
                !(root["skillDatas"] is JArray) || !(root["equippedSkillIDs"] is JArray))
            {
                return false;
            }

            SaveData result = JsonUtility.FromJson<SaveData>(json);
            // JsonUtility가 소수점 끝자리를 바꾸면 진행 해시가 달라지므로 원문에서 읽은 값을 쓴다.
            result.currentScore = (double)root["currentScore"];
            if (result.currentScoreExponent != (long)root["currentScoreExponent"] || HasLegacyFields(root) ||
                ReadInteger(root["tutorialProgress"]) != (int)result.tutorialProgress ||
                result.deferredRewardStartUtcTicks != (long)root["deferredRewardStartUtcTicks"] ||
                root["refinementStoneCount"] != null || !MatchesItems(root["itemDatas"], result.itemDatas) ||
                ReadInteger(root["lastAttendanceDay"]) != result.lastAttendanceDay ||
                ReadInteger(root["attendanceClaimedDays"]) != result.attendanceClaimedDays ||
                ReadInteger(root["attendanceWeekMask"]) != result.attendanceWeekMask ||
                !MatchesMailIds(root["claimedMailIds"], result.claimedMailIds) ||
                !MatchesDungeonEntries(root["dungeonEntries"], result.dungeonEntries) ||
                !MatchesArtifactProgress(root["artifactProgressData"], result.artifactProgressData) ||
                !MatchesRebirth(root["rebirth"], result.rebirth) ||
                ReadInteger(root["highestStage"]) != result.highestStage ||
                ReadInteger(root["rewardStage"]) != result.rewardStage ||
                !MatchesAwakening(root["spiritAwakening"], result.spiritAwakening) ||
                !MatchesList(root["playerStatDatas"], result.playerStatDatas) ||
                !MatchesList(root["spiritStatDatas"], result.spiritStatDatas))
            {
                return false;
            }

            if (!SaveDataComparison.IsValid(result))
            {
                return false;
            }
            result.wasMigrated = needsMigration;
            data = result;
            protectOriginal = false;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>최고층 분리를 포함한 각 버전 변환을 순서대로 실행하고 성공한 경우에만 버전을 올린다.</summary>
    private static bool TryMigrateToCurrentVersion(JObject root, int version)
    {
        while (version < SaveData.CurrentVersion)
        {
            bool migrated = version switch
            {
                1 => TryMigrateV1ToV2(root),
                2 => TryMigrateV2ToV3(root),
                3 => TryMigrateV3ToV4(root),
                4 => TryMigrateV4ToV5(root),
                5 => TryMigrateV5ToV6(root),
                6 => TryMigrateV6ToV7(root),
                7 => TryMigrateV7ToV8(root),
                8 => TryMigrateV8ToV9(root),
                9 => TryMigrateV9ToV10(root),
                10 => TryMigrateV10ToV11(root),
                11 => TryMigrateV11ToV12(root),
                12 => TryMigrateV12ToV13(root),
                13 => TryMigrateV13ToV14(root),
                14 => TryMigrateV14ToV15(root),
                15 => TryMigrateV15ToV16(root),
                _ => false
            };
            if (!migrated)
            {
                return false;
            }

            version++;
            root["saveVersion"] = version;
        }
        return true;
    }

    /// <summary>저장 이력 비교를 위해 유물에 있던 최고층 원본을 값 변경 없이 스테이지 기록으로 옮긴다.</summary>
    private static bool TryMigrateV15ToV16(JObject root)
    {
        if (root["highestStage"] != null || root["artifactProgressData"] is not JObject progress)
        {
            return false;
        }

        // 유물 진행도가 없던 구버전은 최고층을 0으로 읽고 복귀 층을 도달 기록으로 사용한다.
        JToken highestStage = progress["highestStage"];
        root["highestStage"] = highestStage == null ? 0 : ReadInteger(highestStage);
        progress.Remove("highestStage");
        return true;
    }

    /// <summary>환생 도입 전 저장의 골드 정산 기준을 이어받고 빈 각인 기록을 추가한다.</summary>
    private static bool TryMigrateV14ToV15(JObject root)
    {
        if (root["rebirth"] != null || root["rewardStage"] != null)
        {
            return false;
        }

        root["rebirth"] = JObject.Parse(JsonUtility.ToJson(default(RebirthProgress)));

        // 보스에게 패배해 낮은 층으로 돌아온 저장도 이전에 받던 골드가 줄지 않도록 한다.
        int recordedHighestStage = (int?)root["artifactProgressData"]?["highestStage"] ?? 0;
        int currentStage = ReadInteger(root["currentStage"]);
        root["rewardStage"] = Math.Max(1, Math.Max(currentStage, recordedHighestStage));
        return true;
    }

    /// <summary>원문과 복원한 환생 횟수, 최고층, 누적 영혼석과 개별 각인 레벨을 대조한다.</summary>
    private static bool MatchesRebirth(JToken token, RebirthProgress value)
    {
        if (token is not JObject data || ReadInteger(data["count"]) != value.count ||
            ReadInteger(data["bestStage"]) != value.bestStage)
        {
            return false;
        }

        // 누적 영혼석은 다른 레벨 필드와 달리 64비트 정수로 저장한다.
        JToken totalStones = data["totalStones"];
        if (totalStones?.Type != JTokenType.Integer || (long)totalStones != value.totalStones)
        {
            return false;
        }

        return ReadInteger(data["sword"]) == value.sword &&
            ReadInteger(data["critical"]) == value.critical &&
            ReadInteger(data["magic"]) == value.magic &&
            ReadInteger(data["spirit"]) == value.spirit;
    }

    /// <summary>버전 1의 다섯 강화 필드를 버전 2의 그룹별 목록으로 교체한다.</summary>
    private static bool TryMigrateV1ToV2(JObject root)
    {
        if (root["playerStatDatas"] != null || root["spiritStatDatas"] != null)
        {
            return false;
        }

        root["playerStatDatas"] = ConvertLegacyLevels(root, _playerFields);
        root["spiritStatDatas"] = ConvertLegacyLevels(root, _spiritFields);
        return true;
    }

    /// <summary>기존 골드 금액을 유지하고 골드 지수를 0으로 설정한다.</summary>
    private static bool TryMigrateV2ToV3(JObject root)
    {
        if (root["currentScoreExponent"] != null)
        {
            return false;
        }
        root["currentScoreExponent"] = 0L;
        return true;
    }

    /// <summary>이전 저장은 재련석이 없고 아직 출석 보상을 받지 않은 상태로 시작한다.</summary>
    private static bool TryMigrateV3ToV4(JObject root)
    {
        if (root["refinementStoneCount"] != null || root["lastAttendanceDay"] != null ||
            root["attendanceClaimedDays"] != null)
        {
            return false;
        }

        root["refinementStoneCount"] = 0;
        root["lastAttendanceDay"] = 0;
        root["attendanceClaimedDays"] = 0;
        return true;
    }

    /// <summary>기존 재련석 수량을 고정 ID로 옮기고 보유하지 않은 경우 빈 인벤토리를 만든다.</summary>
    private static bool TryMigrateV4ToV5(JObject root)
    {
        int count = ReadInteger(root["refinementStoneCount"]);
        if (count < 0 || root["itemDatas"] != null)
        {
            return false;
        }

        JArray items = new();
        if (count > 0)
        {
            items.Add(new JObject { ["itemId"] = ItemSaveData.RefinementStoneId, ["count"] = count });
        }
        root.Remove("refinementStoneCount");
        root["itemDatas"] = items;
        return true;
    }

    /// <summary>누적 출석 기록을 보존하고 요일별 수령 기록은 빈 상태로 시작한다.</summary>
    private static bool TryMigrateV5ToV6(JObject root)
    {
        if (root["attendanceWeekMask"] != null)
        {
            return false;
        }
        // 구버전의 누적 일차로 실제 수령 요일을 추정하지 않는다. 첫 주간 수령 전에는 기존 진행 해시를 보존한다.
        root["attendanceWeekMask"] = 0;
        return true;
    }

    /// <summary>우편 수령 기록이 없는 저장본에 빈 우편 ID 목록을 추가한다.</summary>
    private static bool TryMigrateV6ToV7(JObject root)
    {
        if (root["claimedMailIds"] != null)
        {
            return false;
        }
        root["claimedMailIds"] = new JArray();
        return true;
    }

    /// <summary>입장 제한이 없던 V7 저장본은 모든 던전의 사용 기록이 없는 상태로 시작한다.</summary>
    private static bool TryMigrateV7ToV8(JObject root)
    {
        if (root["dungeonEntries"] != null)
        {
            return false;
        }
        root["dungeonEntries"] = new JArray();
        return true;
    }

    /// <summary>V8 이전의 복귀 기준은 마지막 저장 시각이므로 별도 보류 기록 없이 시작한다.</summary>
    private static bool TryMigrateV8ToV9(JObject root)
    {
        if (root["deferredRewardStartUtcTicks"] != null)
        {
            return false;
        }
        root["deferredRewardStartUtcTicks"] = 0L;
        return true;
    }

    /// <summary>기존 정수 보유량을 유지한 채 기본 정령과 먹이 진행도 0을 추가한다.</summary>
    private static bool TryMigrateV9ToV10(JObject root)
    {
        if (root["spiritAwakening"] != null)
        {
            return false;
        }
        root["spiritAwakening"] = new JObject { ["grade"] = 0, ["feedCount"] = 0 };
        return true;
    }

    /// <summary>기존 각성 단계와 정수를 유지하고 초월 최초 무료 뽑기 상태를 추가한다.</summary>
    private static bool TryMigrateV10ToV11(JObject root)
    {
        if (root["spiritAwakening"] is not JObject awakening || awakening["transcendence"] != null)
        {
            return false;
        }
        awakening["transcendence"] = JObject.Parse(JsonUtility.ToJson(default(SpiritTranscendenceData)));
        return true;
    }

    /// <summary>기존 프로필에는 첫 전투 안내를 다시 표시하지 않고 이전 진행 해시를 유지한다.</summary>
    private static bool TryMigrateV11ToV12(JObject root)
    {
        if (root["tutorialProgress"] != null)
        {
            return false;
        }
        root["tutorialProgress"] = (int)TutorialProgress.Completed;
        return true;
    }

    /// <summary>기존 획득 및 공용 누적값을 보존하고 추적하지 않았던 조건은 빈 기록으로 시작한다.</summary>
    private static bool TryMigrateV12ToV13(JObject root)
    {
        if (root["artifactProgressData"] == null || root["artifactProgressData"].Type == JTokenType.Null)
        {
            root["artifactProgressData"] = new JObject();
        }
        if (!(root["artifactProgressData"] is JObject progress) || progress["counters"] != null ||
            progress["highestRefinement"] != null || progress["totalEssence"] != null || progress["totalGoldDrops"] != null)
        {
            return false;
        }
        progress["highestRefinement"] = 0;
        progress["totalEssence"] = 0;
        progress["totalGoldDrops"] = 0;
        progress["counters"] = new JArray();
        return true;
    }

    /// <summary>획득·수령 기록과 진행 중인 조건에 같은 고정 ID 대응표를 적용한다.</summary>
    private static bool TryMigrateV13ToV14(JObject root)
    {
        JToken artifacts = root["artifactDatas"];
        if (artifacts != null && artifacts.Type != JTokenType.Null && !TryConvertArtifactIds(artifacts))
        {
            return false;
        }
        return root["artifactProgressData"] is JObject progress && TryConvertArtifactIds(progress["counters"]);
    }

    /// <summary>V13의 30종만 이전하고 새 번호가 섞인 구버전이나 중복 기록은 원본을 보호한다.</summary>
    private static bool TryConvertArtifactIds(JToken token)
    {
        if (token is not JArray records)
        {
            return false;
        }

        HashSet<int> converted = new();
        foreach (JToken entry in records)
        {
            if (entry is not JObject record)
            {
                return false;
            }

            int id = ReadInteger(record["artifactId"]);
            if (id < 0 || id >= 10001)
            {
                return false;
            }
            // 출시 후 도감 순서를 바꿔도 이 대응표는 V13 당시의 식별자를 기준으로 유지한다.
            int newId = id switch
            {
                101 => 10001,
                102 => 10002,
                201 => 10003,
                202 => 10004,
                301 => 10005,
                302 => 10006,
                401 => 10007,
                402 => 10008,
                501 => 10009,
                502 => 10010,
                >= 1001 and <= 1020 => id + 9010,
                _ => id
            };
            if (!converted.Add(newId))
            {
                return false;
            }
            record["artifactId"] = newId;
        }
        return true;
    }

    /// <summary>유물에 구형 최고층이 남거나 개별 조건의 ID와 횟수가 잘못 복원되는 것을 막는다.</summary>
    private static bool MatchesArtifactProgress(JToken token, ArtifactProgressData progress)
    {
        if (!(token is JObject entry) || entry["highestStage"] != null || progress == null || progress.counters == null ||
            ReadInteger(entry["highestRefinement"]) != progress.highestRefinement ||
            ReadInteger(entry["totalEssence"]) != progress.totalEssence ||
            ReadInteger(entry["totalGoldDrops"]) != progress.totalGoldDrops ||
            !(entry["counters"] is JArray records) || records.Count != progress.counters.Count)
        {
            return false;
        }
        for (int i = 0; i < records.Count; i++)
        {
            if (!(records[i] is JObject record) || ReadInteger(record["artifactId"]) != progress.counters[i].artifactId ||
                ReadInteger(record["count"]) != progress.counters[i].count)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>두 형식의 레벨이 섞인 저장본을 구분한다.</summary>
    private static bool HasLegacyFields(JObject root)
    {
        foreach (string field in _playerFields)
        {
            if (root[field] != null)
            {
                return true;
            }
        }
        foreach (string field in _spiritFields)
        {
            if (root[field] != null)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>형식 변환으로 진행 해시나 이력이 달라지면 원문 교체를 중단한다.</summary>
    public static string SerializeForReplacement(SaveData data)
    {
        string json = SaveDataComparison.Serialize(data);
        if (data.wasMigrated && (!TryRead(json, out SaveData restored, out _) ||
            !SaveDataComparison.HaveSameMetadata(data, restored) || !SaveDataComparison.AreEqual(data, restored)))
        {
            throw new InvalidOperationException("저장 변환 결과가 기존 진행과 일치하지 않습니다.");
        }
        return json;
    }

    /// <summary>누락된 필드나 정수 범위 밖의 값이 0으로 복원되는 것을 차단한다.</summary>
    private static int ReadInteger(JToken token)
    {
        if (token == null || token.Type != JTokenType.Integer)
        {
            throw new FormatException("저장 데이터에 정수 필드가 필요합니다.");
        }
        return (int)token;
    }

    /// <summary>구형 필드의 값을 고정 ID에 대응시키고 변환된 필드를 제거한다.</summary>
    private static JArray ConvertLegacyLevels(JObject root, string[] fields)
    {
        JArray result = new();
        for (int i = 0; i < fields.Length; i++)
        {
            int level = ReadInteger(root[fields[i]]);
            if (level < 0)
            {
                throw new FormatException("강화 레벨은 음수일 수 없습니다.");
            }
            result.Add(new JObject { ["statId"] = i + 1, ["level"] = level });
            root.Remove(fields[i]);
        }
        return result;
    }

    /// <summary>누락되거나 잘못된 우편 기록이 빈 목록이나 다른 정수로 복원되는 것을 막는다.</summary>
    private static bool MatchesMailIds(JToken token, List<int> ids)
    {
        if (token is not JArray entries || ids == null || entries.Count != ids.Count)
        {
            return false;
        }
        for (int i = 0; i < ids.Count; i++)
        {
            if (ReadInteger(entries[i]) != ids[i])
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>각성 진행과 두 초월 조합, 위치별 단계가 원본 정수 필드와 일치하는지 확인한다.</summary>
    private static bool MatchesAwakening(JToken token, SpiritAwakeningData progress)
    {
        SpiritTranscendenceData data = progress.transcendence;
        return token is JObject entry && ReadInteger(entry["grade"]) == progress.grade &&
            ReadInteger(entry["feedCount"]) == progress.feedCount && entry["transcendence"] is JObject state &&
            ReadInteger(state["leftLevel"]) == data.leftLevel &&
            ReadInteger(state["abilityLevel"]) == data.abilityLevel &&
            ReadInteger(state["rightLevel"]) == data.rightLevel &&
            MatchesOptions(state["equipped"], data.equipped) && MatchesOptions(state["candidate"], data.candidate);
    }

    /// <summary>누락된 효과 ID를 빈 조합의 0과 구분한다.</summary>
    private static bool MatchesOptions(JToken token, SpiritOptionSet options)
    {
        return token is JObject entry && ReadInteger(entry["leftId"]) == options.leftId &&
            ReadInteger(entry["abilityId"]) == options.abilityId && ReadInteger(entry["rightId"]) == options.rightId;
    }

    /// <summary>입장 기록의 필수 정수 필드가 Unity 역직렬화로 누락되거나 변형되지 않았는지 비교한다.</summary>
    private static bool MatchesDungeonEntries(JToken token, List<DungeonEntryData> records)
    {
        if (token is not JArray entries || records == null || entries.Count != records.Count)
        {
            return false;
        }
        for (int i = 0; i < records.Count; i++)
        {
            if (entries[i] is not JObject entry || ReadInteger(entry["dungeonId"]) != records[i].dungeonId ||
                ReadInteger(entry["lastEntryDay"]) != records[i].lastEntryDay ||
                ReadInteger(entry["usedEntries"]) != records[i].usedEntries)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>원문의 아이템 목록과 Unity가 읽은 모든 ID 및 수량이 일치하는지 확인한다.</summary>
    private static bool MatchesItems(JToken token, List<ItemSaveData> items)
    {
        if (!(token is JArray entries) || items == null || entries.Count != items.Count)
        {
            return false;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (!(entries[i] is JObject item) || ReadInteger(item["itemId"]) != items[i].itemId ||
                ReadInteger(item["count"]) != items[i].count)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Unity 역직렬화 과정에서 스탯 항목이나 필드가 누락되지 않았는지 확인한다.</summary>
    private static bool MatchesList(JToken token, List<StatSaveData> stats)
    {
        if (!(token is JArray entries) || stats == null || entries.Count != stats.Count)
        {
            return false;
        }
        for (int i = 0; i < entries.Count; i++)
        {
            if (!(entries[i] is JObject item) || stats[i] == null ||
                ReadInteger(item["statId"]) != stats[i].statId || ReadInteger(item["level"]) != stats[i].level)
            {
                return false;
            }
        }
        return true;
    }
}

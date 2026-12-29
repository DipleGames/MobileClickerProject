using System;
using System.Globalization;
using UnityEngine;
using System.Security.Cryptography;
using System.Text;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// 클라우드 저장의 기본 형식을 검사하고 비교 화면에 표시할 정보를 만든다.
/// </summary>
public static class SaveDataComparison
{
    /// <summary>
    /// 저장 형식과 진행 이력을 검사해 현재 게임에서 복원할 수 있는지 반환한다.
    /// </summary>
    public static bool TryRead(string json, out SaveData data)
    {
        return SaveDataMigration.TryRead(json, out data, out _);
    }

    /// <summary>그룹 내 ID 중복과 기존 필수 스탯의 누락을 막는다.</summary>
    private static bool AreValidStats(List<StatSaveData> stats, int required)
    {
        if (stats == null || stats.Count < required)
        {
            return false;
        }
        HashSet<int> ids = new();
        foreach (var stat in stats)
        {
            if (stat == null || stat.statId <= 0 || !ids.Add(stat.statId) ||
                stat.level < 0 || (stat.statId > required && stat.level == 0))
            {
                return false;
            }
        }
        for (int id = 1; id <= required; id++)
        {
            if (!ids.Contains(id))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>미수령, 구버전 누적 출석, 요일별 출석 기록을 구분하고 마지막 수령 날짜와 일치하는지 검사한다.</summary>
    private static bool IsValidAttendance(SaveData data)
    {
        int last = data.lastAttendanceDay;
        if (last < 0 || last > DateTime.MaxValue.Ticks / TimeSpan.TicksPerDay)
        {
            return false;
        }
        if (last == 0)
        {
            return data.attendanceClaimedDays == 0 && data.attendanceWeekMask == 0;
        }
        if (data.attendanceWeekMask == 0)
        {
            return data.attendanceClaimedDays >= 1 && data.attendanceClaimedDays <= DailyAttendance.CycleLength;
        }

        // 마지막 수령 요일의 비트가 반드시 켜져 있고 그 뒤 요일에는 기록이 없어야 한다.
        int lastBit = 1 << (last % DailyAttendance.CycleLength);
        return data.attendanceClaimedDays == 0 && data.attendanceWeekMask >= lastBit && data.attendanceWeekMask < lastBit * 2;
    }

    /// <summary>튜토리얼 종료 상태와 진행 중에만 허용할 안내 기록을 구분한다.</summary>
    private static bool IsValidTutorial(TutorialProgress value)
    {
        if (value == TutorialProgress.Completed || value == TutorialProgress.Skipped)
        {
            return true;
        }
        const TutorialProgress allowed = TutorialProgress.Active | TutorialProgress.Attacked |
            TutorialProgress.BossShown | TutorialProgress.RetryPending | TutorialProgress.RetryShown | TutorialProgress.SkillUsed;
        const TutorialProgress retry = TutorialProgress.RetryPending | TutorialProgress.RetryShown;
        return (value & TutorialProgress.Active) != 0 && (value & ~allowed) == 0 && (value & retry) != retry;
    }

    /// <summary>유물별 누적 기록, 튜토리얼, 골드와 아이템 수량, 정령 각성, 복귀 기준, 출석·우편 수령과 던전 입장 기록, 진행 이력, 필수 필드와 목록의 범위 및 중복 ID를 검사한다.</summary>
    public static bool IsValid(SaveData data)
    {
        bool valid = data != null && data.saveRevision >= 0 && data.currentStage >= 0 &&
                data.HasValidGold() && IsValidTutorial(data.tutorialProgress) &&
                data.saveVersion == SaveData.CurrentVersion && data.spiritAwakening.IsValid &&
                data.deferredRewardStartUtcTicks >= SaveData.NoRewardBaseline &&
                data.deferredRewardStartUtcTicks <= DateTime.MaxValue.Ticks &&
                AreValidStats(data.playerStatDatas, SaveData.LegacyPlayerCount) &&
                AreValidStats(data.spiritStatDatas, SaveData.LegacySpiritCount) &&
                data.skillDatas != null && data.equippedSkillIDs != null && data.equippedSkillIDs.Length == 6 &&
                data.refinementLevel >= 0 && data.refinementLevel <= RefinementConfig.MaxLevel &&
                data.itemDatas != null && IsValidAttendance(data) && data.claimedMailIds != null && data.dungeonEntries != null &&
                DateTimeOffset.TryParse(data.lastSaveTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        if (!valid)
        {
            return false;
        }
        if (data.saveAncestors != null)
        {
            if (data.saveAncestors.Count > 128)
            {
                return false;
            }
            foreach (string key in data.saveAncestors)
            {
                if (!TryReadHistoryKey(key, out long revision) || revision >= data.saveRevision)
                {
                    return false;
                }
            }
        }
        HashSet<int> ids = new HashSet<int>();
        foreach (DungeonEntryData entry in data.dungeonEntries)
        {
            if (entry.dungeonId <= 0 || !ids.Add(entry.dungeonId) || entry.usedEntries <= 0 ||
                entry.lastEntryDay <= 0 || entry.lastEntryDay > DateTime.MaxValue.Ticks / TimeSpan.TicksPerDay)
            {
                return false;
            }
        }
        ids.Clear();
        foreach (int mailId in data.claimedMailIds)
        {
            if (mailId <= 0 || !ids.Add(mailId))
            {
                return false;
            }
        }
        ids.Clear();
        foreach (ItemSaveData item in data.itemDatas)
        {
            if (item.itemId <= 0 || item.count <= 0 || !ids.Add(item.itemId))
            {
                return false;
            }
        }
        ids.Clear();
        foreach (SkillData skill in data.skillDatas)
        {
            if (skill == null || skill.skillID < 0 || skill.skillLevel < 0 || !ids.Add(skill.skillID))
            {
                return false;
            }
        }
        ids.Clear();
        if (data.artifactDatas != null)
        {
            foreach (ArtifactData artifact in data.artifactDatas)
            {
                if (artifact == null || artifact.artifactId < 0 || (artifact.isClaimed && !artifact.isUnlocked) || !ids.Add(artifact.artifactId))
                {
                    return false;
                }
            }
        }
        ids.Clear();
        if (data.buffDatas != null)
        {
            foreach (BuffData buff in data.buffDatas)
            {
                if (buff == null || !Enum.IsDefined(typeof(BuffType), buff.buffType) || buff.expiresAtUtcTicks < 0 ||
                    buff.expiresAtUtcTicks > DateTime.MaxValue.Ticks || !ids.Add((int)buff.buffType))
                {
                    return false;
                }
            }
        }
        ArtifactProgressData progress = data.artifactProgressData;
        if (progress == null || progress.totalTapCount < 0 || progress.totalBossKillCount < 0 ||
            progress.totalAdWatchCount < 0 || progress.totalSkillUseCount < 0 || progress.highestStage < 0 ||
            progress.totalEssence < 0 || progress.totalGoldDrops < 0 || progress.highestRefinement < 0 ||
            progress.highestRefinement > RefinementConfig.MaxLevel || progress.counters == null)
        {
            return false;
        }
        ids.Clear();
        foreach (ArtifactCounter counter in progress.counters)
        {
            if (counter.artifactId <= 0 || counter.count <= 0 || !ids.Add(counter.artifactId))
            {
                return false;
            }
        }
        foreach (int id in data.equippedSkillIDs)
        {
            bool found = id == -1;
            foreach (SkillData skill in data.skillDatas)
            {
                if (skill.skillID == id && skill.isUnlocked)
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 저장 시각과 포맷 차이를 제외한 게임 진행이 같은지 확인한다.
    /// </summary>
    public static bool AreEqual(SaveData first, SaveData second)
    {
        return GetContentHash(first) == GetContentHash(second);
    }

    /// <summary>
    /// 기존 해시 순서를 유지하고 출석, 우편, 던전, 정령 성장, 튜토리얼과 비어 있지 않은 유물 기록을 추가한다. 목록은 ID 순으로 쓴다.
    /// </summary>
    public static string GetContentHash(SaveData data)
    {
        if (data == null)
        {
            return string.Empty;
        }
        long started = SaveDiagnostics.BeginSample(SaveDiagnostics.Metric.Hash);
        try
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true))
            using (SHA256 algorithm = SHA256.Create())
            {
                writer.Write(data.currentStage);
                writer.Write(data.currentScore == 0 ? 0d : data.currentScore);
                if (data.currentScoreExponent != 0)
                {
                    writer.Write(data.currentScoreExponent);
                }
                // 기존 해시의 다섯 정수 순서와 크기를 유지한다.
                WriteLegacyLevels(writer, data.playerStatDatas, SaveData.LegacyPlayerCount);
                WriteLegacyLevels(writer, data.spiritStatDatas, SaveData.LegacySpiritCount);
                List<SkillData> skills = data.skillDatas == null ? new List<SkillData>() : new List<SkillData>(data.skillDatas);
                skills.Sort((a, b) => a.skillID.CompareTo(b.skillID));
                writer.Write(skills.Count);
                foreach (SkillData skill in skills)
                {
                    writer.Write(skill.skillID);
                    writer.Write(skill.skillLevel);
                    writer.Write(skill.isUnlocked);
                }
                List<ArtifactData> artifacts = data.artifactDatas == null ? new List<ArtifactData>() : new List<ArtifactData>(data.artifactDatas);
                artifacts.Sort((a, b) => a.artifactId.CompareTo(b.artifactId));
                writer.Write(artifacts.Count);
                foreach (ArtifactData artifact in artifacts)
                {
                    writer.Write(artifact.artifactId);
                    writer.Write(artifact.isUnlocked);
                    writer.Write(artifact.isClaimed);
                }
                List<BuffData> buffs = data.buffDatas == null ? new List<BuffData>() : new List<BuffData>(data.buffDatas);
                buffs.Sort((a, b) => a.buffType.CompareTo(b.buffType));
                writer.Write(buffs.Count);
                foreach (BuffData buff in buffs)
                {
                    writer.Write((int)buff.buffType);
                    writer.Write(buff.expiresAtUtcTicks);
                }
                ArtifactProgressData progress = data.artifactProgressData;
                writer.Write(progress?.totalTapCount ?? 0);
                writer.Write(progress?.totalBossKillCount ?? 0);
                writer.Write(progress?.totalAdWatchCount ?? 0);
                writer.Write(progress?.totalSkillUseCount ?? 0);
                writer.Write(progress?.highestStage ?? 0);
                foreach (int id in data.equippedSkillIDs)
                {
                    writer.Write(id);
                }
                WriteExtraLevels(writer, data.playerStatDatas, SaveData.LegacyPlayerCount, 1);
                WriteExtraLevels(writer, data.spiritStatDatas, SaveData.LegacySpiritCount, 2);
                if (data.refinementLevel > 0)
                {
                    writer.Write(data.refinementLevel);
                }
                int stoneCount = ItemSaveData.GetCount(data.itemDatas, ItemSaveData.RefinementStoneId);
                if (stoneCount > 0 || data.lastAttendanceDay > 0)
                {
                    writer.Write("attendance");
                    writer.Write(stoneCount);
                    writer.Write(data.lastAttendanceDay);
                    writer.Write(data.attendanceClaimedDays);
                    if (data.attendanceWeekMask != 0)
                    {
                        writer.Write(data.attendanceWeekMask);
                    }
                }
                if (data.itemDatas.Count > (stoneCount > 0 ? 1 : 0))
                {
                    List<ItemSaveData> items = data.itemDatas.FindAll(item => item.itemId != ItemSaveData.RefinementStoneId);
                    items.Sort((a, b) => a.itemId.CompareTo(b.itemId));
                    writer.Write("items");
                    writer.Write(items.Count);
                    foreach (ItemSaveData item in items)
                    {
                        writer.Write(item.itemId);
                        writer.Write(item.count);
                    }
                }
                if (data.claimedMailIds.Count > 0)
                {
                    var mailIds = new List<int>(data.claimedMailIds);
                    mailIds.Sort();
                    writer.Write("claimedMailIds");
                    writer.Write(mailIds.Count);
                    foreach (int id in mailIds)
                    {
                        writer.Write(id);
                    }
                }
                if (data.dungeonEntries.Count > 0)
                {
                    var entries = new List<DungeonEntryData>(data.dungeonEntries);
                    entries.Sort((first, second) => first.dungeonId.CompareTo(second.dungeonId));
                    writer.Write("dungeonEntries");
                    writer.Write(entries.Count);
                    foreach (DungeonEntryData entry in entries)
                    {
                        writer.Write(entry.dungeonId);
                        writer.Write(entry.lastEntryDay);
                        writer.Write(entry.usedEntries);
                    }
                }
                if (data.spiritAwakening.grade != 0 || data.spiritAwakening.feedCount != 0)
                {
                    writer.Write("spiritAwakening");
                    writer.Write(data.spiritAwakening.grade);
                    writer.Write(data.spiritAwakening.feedCount);
                }
                SpiritTranscendenceData state = data.spiritAwakening.transcendence;
                if (!state.IsEmpty)
                {
                    writer.Write("spiritTranscendence");
                    WriteOptions(writer, state.equipped);
                    WriteOptions(writer, state.candidate);
                    writer.Write(state.leftLevel);
                    writer.Write(state.abilityLevel);
                    writer.Write(state.rightLevel);
                }
                if (data.tutorialProgress != TutorialProgress.Completed)
                {
                    writer.Write("tutorialProgress");
                    writer.Write((int)data.tutorialProgress);
                }
                // V12의 빈 추가 기록은 이전 진행 해시를 그대로 사용한다.
                if (progress != null && (progress.totalEssence != 0 || progress.totalGoldDrops != 0 ||
                    progress.highestRefinement != 0 || progress.counters.Count != 0))
                {
                    writer.Write("artifactProgress");
                    writer.Write(progress.highestRefinement);
                    writer.Write(progress.totalEssence);
                    writer.Write(progress.totalGoldDrops);
                    var counters = new List<ArtifactCounter>(progress.counters);
                    counters.Sort((a, b) => a.artifactId.CompareTo(b.artifactId));
                    writer.Write(counters.Count);
                    foreach (ArtifactCounter counter in counters)
                    {
                        writer.Write(counter.artifactId);
                        writer.Write(counter.count);
                    }
                }
                writer.Flush();
                return BitConverter.ToString(algorithm.ComputeHash(stream.GetBuffer(), 0, (int)stream.Length)).Replace("-", string.Empty);
            }
        }
        finally
        {
            SaveDiagnostics.EndSample(SaveDiagnostics.Metric.Hash, started);
        }
    }

    /// <summary>효과의 카탈로그 순서와 무관하게 화면 왼쪽부터 세 ID를 기록한다.</summary>
    private static void WriteOptions(BinaryWriter writer, SpiritOptionSet options)
    {
        writer.Write(options.leftId);
        writer.Write(options.abilityId);
        writer.Write(options.rightId);
    }

    /// <summary>기존 필드에 해당하는 레벨을 고정 ID 순으로 기록한다.</summary>
    private static void WriteLegacyLevels(BinaryWriter writer, List<StatSaveData> stats, int count)
    {
        for (int id = 1; id <= count; id++)
        {
            writer.Write(StatSaveData.GetLevel(stats, id));
        }
    }

    /// <summary>추가 강화가 있을 때만 그룹·ID·레벨을 기존 해시 입력 뒤에 붙인다.</summary>
    private static void WriteExtraLevels(BinaryWriter writer, List<StatSaveData> stats, int count, int group)
    {
        if (stats.Count <= count)
        {
            return;
        }
        List<StatSaveData> sorted = new(stats);
        sorted.Sort((a, b) => a.statId.CompareTo(b.statId));
        foreach (var stat in sorted)
        {
            if (stat.statId > count && stat.level > 1)
            {
                writer.Write(group);
                writer.Write(stat.statId);
                writer.Write(stat.level);
            }
        }
    }

    /// <summary>저장 이력과 클라우드 확인 기록에서 같은 형식의 진행 번호와 해시를 검사한다.</summary>
    internal static bool TryReadHistoryKey(string key, out long revision)
    {
        revision = 0;
        int separator = key == null ? -1 : key.IndexOf(':');
        return separator > 0 &&
            long.TryParse(key.Substring(0, separator), NumberStyles.None, CultureInfo.InvariantCulture, out revision) &&
            revision >= 0 && IsValidHash(key.Substring(separator + 1));
    }

    /// <summary>Revision과 내용 해시를 함께 사용해 저장본을 식별한다.</summary>
    public static string GetHistoryKey(SaveData data, string hash)
    {
        return data.saveRevision.ToString(CultureInfo.InvariantCulture) + ":" + hash;
    }

    /// <summary>동일하거나 증명 가능한 후손만 선택하며 독립 분기는 선택 대상으로 남긴다.</summary>
    public static int ChooseSave(SaveData first, string firstHash, SaveData second, string secondHash)
    {
        if (first == null)
        {
            return 1;
        }
        if (second == null)
        {
            return -1;
        }
        if (firstHash == secondHash)
        {
            if (first.saveRevision != second.saveRevision)
            {
                return first.saveRevision > second.saveRevision ? -1 : 1;
            }
            return DateTimeOffset.Parse(first.lastSaveTime) > DateTimeOffset.Parse(second.lastSaveTime) ? -1 : 1;
        }
        if (first.saveRevision > second.saveRevision && first.saveAncestors != null &&
            first.saveAncestors.Contains(GetHistoryKey(second, secondHash)))
        {
            return -1;
        }
        if (second.saveRevision > first.saveRevision && second.saveAncestors != null &&
            second.saveAncestors.Contains(GetHistoryKey(first, firstHash)))
        {
            return 1;
        }
        return 0;
    }

    /// <summary>내용 해시가 같은 두 저장본의 저장 시각, 미정산 복귀 기준과 이력도 같은지 확인한다.</summary>
    public static bool HaveSameMetadata(SaveData first, SaveData second)
    {
        if (first.saveRevision != second.saveRevision || first.lastSaveTime != second.lastSaveTime ||
            first.deferredRewardStartUtcTicks != second.deferredRewardStartUtcTicks)
        {
            return false;
        }
        int count = first.saveAncestors?.Count ?? 0;
        if (count != (second.saveAncestors?.Count ?? 0))
        {
            return false;
        }
        for (int i = 0; i < count; i++)
        {
            if (first.saveAncestors[i] != second.saveAncestors[i])
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>해시 문자열의 길이와 16진수 형식을 확인한다.</summary>
    public static bool IsValidHash(string hash)
    {
        if (hash == null || hash.Length != 64)
        {
            return false;
        }
        foreach (char value in hash)
        {
            if (!((value >= '0' && value <= '9') || (value >= 'A' && value <= 'F')))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>저장 스냅샷을 읽기 쉬운 JSON으로 생성하고 개발용 시간을 측정한다.</summary>
    public static string Serialize(SaveData data)
    {
        long started = SaveDiagnostics.BeginSample(SaveDiagnostics.Metric.Serialize);
        try
        {
            return JsonUtility.ToJson(data, true);
        }
        finally
        {
            SaveDiagnostics.EndSample(SaveDiagnostics.Metric.Serialize, started);
        }
    }

    /// <summary>선택이 필요한 때에만 실제로 다른 저장 필드를 개발 로그로 출력한다.</summary>
    [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    public static void LogDifferences(SaveData local, SaveData cloud)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        LogFieldDifferences("SaveData", local, cloud);
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>ID 목록은 순서와 무관하게 비교하고 슬롯 배열은 인덱스로 비교한다.</summary>
    private static void LogFieldDifferences(string path, object local, object cloud)
    {
        if (Equals(local, cloud))
        {
            return;
        }
        if (local == null || cloud == null)
        {
            SaveDiagnostics.Log($"저장 차이 {path}: local={local ?? "null"}, cloud={cloud ?? "null"}");
            return;
        }
        Type type = local.GetType();
        if (type.IsPrimitive || type.IsEnum || local is string)
        {
            SaveDiagnostics.Log($"저장 차이 {path}: local={local}, cloud={cloud}");
            return;
        }
        if (local is System.Collections.IList a && cloud is System.Collections.IList b)
        {
            Dictionary<string, object> entries = new Dictionary<string, object>();
            for (int i = 0; i < b.Count; i++)
            {
                entries[GetEntryKey(b[i], i)] = b[i];
            }
            for (int i = 0; i < a.Count; i++)
            {
                string key = GetEntryKey(a[i], i);
                entries.TryGetValue(key, out object other);
                LogFieldDifferences(path + "[" + key + "]", a[i], other);
                entries.Remove(key);
            }
            foreach (KeyValuePair<string, object> entry in entries)
            {
                LogFieldDifferences(path + "[" + entry.Key + "]", null, entry.Value);
            }
            return;
        }
        foreach (System.Reflection.FieldInfo field in type.GetFields())
        {
            if (field.Name == nameof(SaveData.lastSaveTime))
            {
                continue;
            }
            LogFieldDifferences(path + "." + field.Name, field.GetValue(local), field.GetValue(cloud));
        }
    }

    /// <summary>던전 등 데이터 목록의 고유 번호 또는 장착 슬롯 인덱스를 반환한다.</summary>
    private static string GetEntryKey(object entry, int index)
    {
        if (entry != null)
        {
            Type type = entry.GetType();
            System.Reflection.FieldInfo id = type.GetField("statId") ?? type.GetField("skillID") ??
                type.GetField("artifactId") ?? type.GetField("buffType") ?? type.GetField("dungeonId");
            if (id != null)
            {
                return id.GetValue(entry).ToString();
            }
        }
        return index.ToString();
    }
#endif

    /// <summary>
    /// 저장 선택 화면에 스테이지, 확장 골드를 포함한 잔액, 성장 수준과 시각을 표시한다.
    /// </summary>
    public static string Describe(SaveData data)
    {
        string time = DateTimeOffset.TryParse(data.lastSaveTime, out DateTimeOffset savedAt)
            ? savedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "알 수 없음";
        var player = data.playerStatDatas;
        var spirit = data.spiritStatDatas;
        string gold = data.currentScoreExponent == 0 ? data.currentScore.ToString("N0") : NumberFormatter.Format(data.Gold);
        return $"Revision {data.saveRevision} · 스테이지 {data.currentStage} · 골드 {gold}\n" +
            $"공격 {StatSaveData.GetLevel(player, 1)} · 주문 {StatSaveData.GetLevel(player, 2)} · 드롭 {StatSaveData.GetLevel(player, 3)}\n" +
            $"정령 공격 {StatSaveData.GetLevel(spirit, 1)} · 속도 {StatSaveData.GetLevel(spirit, 2)}\n저장: {time}";
    }
}

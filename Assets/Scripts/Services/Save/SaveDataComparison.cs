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
    /// 현재 게임에서 복원할 수 있는 진행 데이터인지 검사한다.
    /// </summary>
    public static bool TryRead(string json, out SaveData data)
    {
        data = null;
        if (string.IsNullOrWhiteSpace(json) || !json.TrimStart().StartsWith("{") || !json.TrimEnd().EndsWith("}") ||
            !json.Contains("\"currentStage\"") || !json.Contains("\"lastSaveTime\"") || !json.Contains("\"currentScore\"") ||
            !json.Contains("\"currentAttackLevel\"") || !json.Contains("\"currentAbilityLevel\"") ||
            !json.Contains("\"currentDropLevel\"") || !json.Contains("\"currentSpritAttackPowerLevel\"") ||
            !json.Contains("\"currentSpritAttackIntervalLevel\"") || !json.Contains("\"skillDatas\"") || !json.Contains("\"equippedSkillIDs\""))
        {
            return false;
        }
        try
        {
            data = JsonUtility.FromJson<SaveData>(json);
            return IsValid(data);
        }
        catch (Exception)
        {
            data = null;
            return false;
        }
    }

    /// <summary>기존 필수 필드와 선택 목록의 범위 및 중복 ID를 검증한다.</summary>
    public static bool IsValid(SaveData data)
    {
        bool valid = data != null && data.saveRevision >= 0 && data.currentStage >= 0 &&
                !double.IsNaN(data.currentScore) && !double.IsInfinity(data.currentScore) && data.currentScore >= 0 &&
                data.currentAttackLevel >= 0 && data.currentAbilityLevel >= 0 && data.currentDropLevel >= 0 &&
                data.currentSpritAttackPowerLevel >= 0 && data.currentSpritAttackIntervalLevel >= 0 &&
                data.skillDatas != null && data.equippedSkillIDs != null && data.equippedSkillIDs.Length == 6 &&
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
                int separator = key == null ? -1 : key.IndexOf(':');
                if (separator <= 0 || !long.TryParse(key.Substring(0, separator), NumberStyles.None, CultureInfo.InvariantCulture, out long revision) ||
                    revision < 0 || revision >= data.saveRevision || !IsValidHash(key.Substring(separator + 1)))
                {
                    return false;
                }
            }
        }
        HashSet<int> ids = new HashSet<int>();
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
        if (progress != null && (progress.totalTapCount < 0 || progress.totalBossKillCount < 0 ||
            progress.totalAdWatchCount < 0 || progress.totalSkillUseCount < 0 || progress.highestStage < 0))
        {
            return false;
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
    /// 시각을 제외한 필드를 ID 순서로 기록해 JSON 복제 없이 내용 해시를 계산한다.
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
                writer.Write(data.currentAttackLevel);
                writer.Write(data.currentAbilityLevel);
                writer.Write(data.currentDropLevel);
                writer.Write(data.currentSpritAttackPowerLevel);
                writer.Write(data.currentSpritAttackIntervalLevel);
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
                writer.Flush();
                return BitConverter.ToString(algorithm.ComputeHash(stream.GetBuffer(), 0, (int)stream.Length)).Replace("-", string.Empty);
            }
        }
        finally
        {
            SaveDiagnostics.EndSample(SaveDiagnostics.Metric.Hash, started);
        }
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

    /// <summary>내용 해시가 같은 두 저장본의 시각과 이력 메타데이터도 같은지 확인한다.</summary>
    public static bool HaveSameMetadata(SaveData first, SaveData second)
    {
        if (first.saveRevision != second.saveRevision || first.lastSaveTime != second.lastSaveTime)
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

    /// <summary>데이터 목록의 ID 또는 장착 슬롯 인덱스를 반환한다.</summary>
    private static string GetEntryKey(object entry, int index)
    {
        if (entry != null)
        {
            Type type = entry.GetType();
            System.Reflection.FieldInfo id = type.GetField("skillID") ?? type.GetField("artifactId") ?? type.GetField("buffType");
            if (id != null)
            {
                return id.GetValue(entry).ToString();
            }
        }
        return index.ToString();
    }
#endif

    /// <summary>
    /// 저장 선택에 필요한 스테이지, 골드, 성장 수준과 시각을 반환한다.
    /// </summary>
    public static string Describe(SaveData data)
    {
        string time = DateTimeOffset.TryParse(data.lastSaveTime, out DateTimeOffset savedAt)
            ? savedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "알 수 없음";
        return $"Revision {data.saveRevision} · 스테이지 {data.currentStage} · 골드 {data.currentScore:N0}\n공격 {data.currentAttackLevel} · 주문 {data.currentAbilityLevel} · 드롭 {data.currentDropLevel}\n정령 공격 {data.currentSpritAttackPowerLevel} · 속도 {data.currentSpritAttackIntervalLevel}\n저장: {time}";
    }
}

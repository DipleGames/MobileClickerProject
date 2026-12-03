using System;
using System.Globalization;
using UnityEngine;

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
            !json.Contains("\"currentStage\"") || !json.Contains("\"lastSaveTime\""))
        {
            return false;
        }
        try
        {
            data = JsonUtility.FromJson<SaveData>(json);
            return data != null && data.currentStage >= 0 &&
                !double.IsNaN(data.currentScore) && !double.IsInfinity(data.currentScore) && data.currentScore >= 0 &&
                data.currentAttackLevel >= 0 && data.currentAbilityLevel >= 0 && data.currentDropLevel >= 0 &&
                data.currentSpritAttackPowerLevel >= 0 && data.currentSpritAttackIntervalLevel >= 0 &&
                data.skillDatas != null && data.equippedSkillIDs != null && data.equippedSkillIDs.Length == 6 &&
                DateTimeOffset.TryParse(data.lastSaveTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        }
        catch (Exception)
        {
            data = null;
            return false;
        }
    }

    /// <summary>
    /// 포맷 차이를 제외한 게임 저장 내용이 같은지 확인한다.
    /// </summary>
    public static bool AreEqual(SaveData first, SaveData second)
    {
        return JsonUtility.ToJson(first) == JsonUtility.ToJson(second);
    }

    /// <summary>
    /// 저장 선택에 필요한 스테이지, 골드, 성장 수준과 시각을 반환한다.
    /// </summary>
    public static string Describe(SaveData data)
    {
        string time = DateTimeOffset.TryParse(data.lastSaveTime, out DateTimeOffset savedAt)
            ? savedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "알 수 없음";
        return $"스테이지 {data.currentStage} · 골드 {data.currentScore:N0}\n공격 {data.currentAttackLevel} · 주문 {data.currentAbilityLevel} · 드롭 {data.currentDropLevel}\n정령 공격 {data.currentSpritAttackPowerLevel} · 속도 {data.currentSpritAttackIntervalLevel}\n저장: {time}";
    }
}

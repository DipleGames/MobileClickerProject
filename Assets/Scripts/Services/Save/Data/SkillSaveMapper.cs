using System.Collections.Generic;

/// <summary>저장된 스킬 ID를 현재 ID로 변환하고 저장본과 전투용 진행 상태를 분리한다.</summary>
internal static class SkillSaveMapper
{
    /// <summary>이전 공격 스킬 ID 0~5만 101~106으로 옮기고 빈 슬롯과 새 ID는 보존한다.</summary>
    public static int ResolveSavedSkillId(int id)
    {
        return id >= 0 && id <= 5 ? 101 + id : id;
    }

    /// <summary>이전 ID와 현재 ID가 같은 스킬을 가리키면 현재 ID로 저장된 기록을 우선한다.</summary>
    public static Dictionary<int, SkillData> IndexSavedSkills(List<SkillData> savedSkills)
    {
        Dictionary<int, SkillData> byId = new();
        if (savedSkills == null)
        {
            return byId;
        }

        foreach (SkillData data in savedSkills)
        {
            if (data == null)
            {
                continue;
            }

            int id = ResolveSavedSkillId(data.skillID);
            if (id == data.skillID || !byId.ContainsKey(id))
            {
                byId[id] = data;
            }
        }
        return byId;
    }

    /// <summary>레벨과 습득 여부를 복사한다. 기록이 없는 스킬은 미습득 1레벨로 시작한다.</summary>
    public static SkillData CreateSkillData(int skillId, SkillData source)
    {
        return new SkillData
        {
            skillID = skillId,
            skillLevel = source?.skillLevel ?? 1,
            isUnlocked = source?.isUnlocked ?? false
        };
    }
}

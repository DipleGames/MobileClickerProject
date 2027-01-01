/// <summary>게임 객체를 조회하지 않고 한 번의 행동이 어떤 유물 기록에 해당하는지 판정한다.</summary>
internal static class ArtifactConditionEvaluator
{
    /// <summary>분노 게이지와 백분율을 같은 단위에서 비교하고 경계의 단정밀도 반올림 오차를 허용한다.</summary>
    private static bool MeetsRage(float gauge, int percent)
    {
        float threshold = percent / 100f;
        return gauge >= threshold || UnityEngine.Mathf.Approximately(gauge, threshold);
    }

    /// <summary>시전과 적중, 입력, 저주 조합마다 해당하는 필터만 적용한다.</summary>
    internal static bool Matches(ArtifactUnlockCondition condition, in ArtifactEvent action)
    {
        if (condition.conditionType != action.Type)
        {
            return false;
        }
        switch (action.Type)
        {
            case ArtifactConditionType.RageTap:
                return MeetsRage(action.Rage, condition.minRage);
            case ArtifactConditionType.CurseCombination:
                return action.CurseCount == condition.curseCount;
            case ArtifactConditionType.AttackHit:
                if (action.Source != condition.source || (condition.criticalOnly && !action.Critical))
                {
                    return false;
                }
                break;
            case ArtifactConditionType.SkillCast:
                if (condition.skill == null || action.Skill != condition.skill ||
                    (condition.maxHealth > 0 && action.Health > condition.maxHealth / 100d))
                {
                    return false;
                }
                break;
            case ArtifactConditionType.MarkTriggered:
                return true;
            default:
                return false;
        }

        bool targetMatches = condition.target == ArtifactTarget.Any || condition.target == action.Target ||
            (condition.target == ArtifactTarget.Boss && action.Target == ArtifactTarget.LayerBoss);
        return targetMatches && action.Grade >= condition.minGrade && MeetsRage(action.Rage, condition.minRage) &&
            (action.Curses & condition.curses) == condition.curses;
    }
}

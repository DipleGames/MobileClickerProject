/// <summary>등급별 권장 범위와 같은 행동의 단계별 보상을 검사하며 설정 원본은 변경하지 않는다.</summary>
internal static class ArtifactRecommendations
{
    /// <summary>일반 공격력과 영웅 치명타 확률은 단계별 보상 범위를, 나머지는 등급별 권장값을 비교한다.</summary>
    internal static bool IsRecommended(ArtifactRarity rarity, ArtifactEffect effect, out string range)
    {
        int expected = (effect.effectType, rarity) switch
        {
            (ArtifactEffectType.AttackPower, ArtifactRarity.Common) => 1,
            (ArtifactEffectType.AttackPower, ArtifactRarity.Rare) => 5,
            (ArtifactEffectType.AttackPower, ArtifactRarity.Epic) => 8,
            (ArtifactEffectType.AttackPower, ArtifactRarity.Legendary) => 12,
            (ArtifactEffectType.CriticalChance, ArtifactRarity.Rare) => 2,
            (ArtifactEffectType.CriticalChance, ArtifactRarity.Epic) => 3,
            (ArtifactEffectType.CriticalChance, ArtifactRarity.Legendary) => 5,
            (ArtifactEffectType.CriticalChance, ArtifactRarity.Mythic) => 6,
            (ArtifactEffectType.CriticalValue, ArtifactRarity.Rare) => 4,
            (ArtifactEffectType.CriticalValue, ArtifactRarity.Epic) => 8,
            (ArtifactEffectType.GoldGain, ArtifactRarity.Common) => 3,
            (ArtifactEffectType.GoldGain, ArtifactRarity.Rare) => 8,
            (ArtifactEffectType.GoldGain, ArtifactRarity.Legendary) => 15,
            (ArtifactEffectType.SpiritDamage, ArtifactRarity.Common) => 5,
            (ArtifactEffectType.SpiritDamage, ArtifactRarity.Rare) => 10,
            (ArtifactEffectType.SpiritDamage, ArtifactRarity.Epic) => 20,
            (ArtifactEffectType.SpiritDamage, ArtifactRarity.Legendary) => 30,
            (ArtifactEffectType.SpiritDamage, ArtifactRarity.Mythic) => 50,
            (ArtifactEffectType.SkillDamage, ArtifactRarity.Common) => 3,
            (ArtifactEffectType.SkillDamage, ArtifactRarity.Rare) => 7,
            (ArtifactEffectType.SkillDamage, ArtifactRarity.Epic) => 10,
            (ArtifactEffectType.SkillDamage, ArtifactRarity.Legendary) => 16,
            (ArtifactEffectType.SkillCooldown, ArtifactRarity.Common) => 5,
            (ArtifactEffectType.SkillCooldown, ArtifactRarity.Rare) => 10,
            (ArtifactEffectType.OfflineReward, ArtifactRarity.Common) => 3,
            (ArtifactEffectType.OfflineReward, ArtifactRarity.Rare) => 8,
            (ArtifactEffectType.OfflineReward, ArtifactRarity.Epic) => 12,
            (ArtifactEffectType.OfflineReward, ArtifactRarity.Legendary) => 16,
            _ => 0
        };
        if (expected == 0)
        {
            range = "기준 미설정";
            return false;
        }
        bool chance = effect.effectType == ArtifactEffectType.CriticalChance;
        int maximum = (effect.effectType, rarity) switch
        {
            (ArtifactEffectType.AttackPower, ArtifactRarity.Common) => 3,
            (ArtifactEffectType.CriticalChance, ArtifactRarity.Epic) => 4,
            _ => expected
        };
        string unit = chance ? "%p" : "%";
        range = expected == maximum ? $"{expected}{unit}" : $"{expected}~{maximum}{unit}";
        double displayed = effect.value * 100d;
        return displayed >= expected - 0.000001d && displayed <= maximum + 0.000001d;
    }

    /// <summary>같은 행동으로 더 일찍 얻는 유물 중 현재 효과와 같거나 큰 보상을 찾는다.</summary>
    internal static ArtifactConfig FindRewardConflict(ArtifactConfig[] configs, ArtifactConfig current, ArtifactEffect effect)
    {
        ArtifactUnlockCondition goal = current.condition;
        if (goal == null || effect == null)
        {
            return null;
        }
        foreach (ArtifactConfig other in configs)
        {
            if (other == null || other.condition == null || other.effects == null ||
                other.condition.requiredValue >= goal.requiredValue || !HasSameAction(goal, other.condition))
            {
                continue;
            }
            foreach (ArtifactEffect previous in other.effects)
            {
                if (previous != null && previous.effectType == effect.effectType && previous.value >= effect.value)
                {
                    return other;
                }
            }
        }
        return null;
    }

    /// <summary>공용 기록은 종류를, 개별 기록은 해당 행동을 집계하는 필터까지 비교한다.</summary>
    private static bool HasSameAction(ArtifactUnlockCondition a, ArtifactUnlockCondition b)
    {
        if (a.conditionType != b.conditionType)
        {
            return false;
        }
        switch (a.conditionType)
        {
            case ArtifactConditionType.RageTap:
                return a.minRage == b.minRage;
            case ArtifactConditionType.CurseCombination:
                return a.curseCount == b.curseCount;
            case ArtifactConditionType.AttackHit:
                if (a.source != b.source || a.criticalOnly != b.criticalOnly)
                {
                    return false;
                }
                break;
            case ArtifactConditionType.SkillCast:
                if (a.skill == null || a.skill != b.skill || a.maxHealth != b.maxHealth)
                {
                    return false;
                }
                break;
            default:
                return true;
        }
        return a.target == b.target && a.minGrade == b.minGrade && a.minRage == b.minRage && a.curses == b.curses;
    }
}

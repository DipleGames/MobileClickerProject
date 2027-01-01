using System.Collections.Generic;
using UnityEngine;

/// <summary>도감과 획득 화면의 달성 조건과 효과 문구를 만들고 화면별 표시 형식을 유지한다.</summary>
public static class ArtifactText
{
    /// <summary>등급별 이름, 눈금 강조색, 중앙 광채와 외곽 배경색을 함께 결정한다.</summary>
    internal static (string Label, Color32 Accent, Color32 Glow, Color32 Background) GetRarityStyle(ArtifactRarity rarity)
    {
        return rarity switch
        {
            ArtifactRarity.Rare => ("희귀", new(82, 208, 255, 255), new(0, 112, 242, 255), new(1, 19, 48, 248)),
            ArtifactRarity.Epic => ("영웅", new(244, 156, 255, 255), new(160, 40, 202, 255), new(30, 3, 48, 248)),
            ArtifactRarity.Legendary => ("전설", new(255, 225, 67, 255), new(248, 143, 9, 255), new(42, 18, 2, 248)),
            ArtifactRarity.Mythic => ("신화", new(255, 105, 109, 255), new(244, 20, 52, 255), new(52, 4, 9, 248)),
            _ => ("일반", new(232, 237, 247, 255), new(133, 145, 168, 255), new(17, 21, 30, 248))
        };
    }

    /// <summary>해금 조건의 종류에 맞춰 목표 수치와 단위를 표시한다.</summary>
    internal static string CreateConditionText(ArtifactConfig artifactConfig)
    {
        var condition = artifactConfig.condition;
        string value = condition.requiredValue.ToString("N0");

        return condition.conditionType switch
        {
            ArtifactConditionType.TapCount => $"누적 터치 {value}회 달성",
            ArtifactConditionType.BossKillCount => $"보스 {value}회 처치",
            ArtifactConditionType.AdWatchCount => $"광고 {value}회 시청",
            ArtifactConditionType.HighestStage => $"스테이지 {value} 도달",
            ArtifactConditionType.SkillUseCount => $"스킬 {value}회 사용",
            ArtifactConditionType.RefinementLevel => $"재련 +{value} 달성",
            ArtifactConditionType.AwakeningGrade => $"정령 각성 {value}단계 달성",
            ArtifactConditionType.EssenceReceived => $"광산 정수 {value}개 획득",
            ArtifactConditionType.GoldDropped => $"골드 드롭 {value}회",
            ArtifactConditionType.RageTap => $"분노 {condition.minRage}% 이상 평타 {value}회",
            ArtifactConditionType.CurseCombination => $"저주 {condition.curseCount}종 동시 적용 {value}회",
            ArtifactConditionType.MarkTriggered => $"낙인 폭발 {value}회",
            ArtifactConditionType.AttackHit or ArtifactConditionType.SkillCast => CreateCombatCondition(condition, value),
            _ => "알 수 없는 해금 조건"
        };
    }

    /// <summary>공개된 유물의 실제 전투 필터와 목표를 짧은 문구로 조합한다.</summary>
    private static string CreateCombatCondition(ArtifactUnlockCondition condition, string value)
    {
        List<string> parts = new();
        if (condition.target != ArtifactTarget.Any)
        {
            parts.Add(condition.target == ArtifactTarget.LayerBoss ? "계층 보스" : "보스");
        }
        if (condition.minGrade > 0)
        {
            parts.Add($"각성 {condition.minGrade}단계 이상");
        }
        if (condition.minRage > 0)
        {
            parts.Add($"분노 {condition.minRage}% 이상");
        }
        if (condition.curses != ArtifactCurses.None)
        {
            var names = new List<string>();
            foreach (CurseKind kind in System.Enum.GetValues(typeof(CurseKind)))
            {
                if (((int)condition.curses & (1 << (int)kind)) == 0)
                {
                    continue;
                }
                names.Add(kind switch
                {
                    CurseKind.Poison => "맹독",
                    CurseKind.Bleed => "출혈",
                    CurseKind.Mark => "낙인",
                    CurseKind.Shock => "감전",
                    CurseKind.Freeze => "빙결",
                    _ => "죽음의 저주"
                });
            }
            parts.Add(string.Join("·", names) + " 중");
        }
        if (condition.conditionType == ArtifactConditionType.SkillCast)
        {
            if (condition.maxHealth > 0)
            {
                parts.Add($"적 체력 {condition.maxHealth}% 이하");
            }
            parts.Add(condition.skill.skillName);
        }
        else
        {
            parts.Add(condition.source switch
            {
                DamageSource.SpiritBasic => condition.criticalOnly ? "정령 치명타" : "정령 평타",
                DamageSource.HeroBasic => condition.criticalOnly ? "용사 치명타" : "용사 평타",
                DamageSource.HeroSkill => "스킬 적중",
                DamageSource.SpiritMana => "정령 마력탄",
                DamageSource.SpiritAbility => "정령 능력",
                _ => "저주 직격"
            });
        }
        parts.Add(value + "회");
        return string.Join(" ", parts);
    }

    /// <summary>도감, 보유 효과와 편집기에서 같은 능력치 이름을 사용한다.</summary>
    public static string GetEffectName(ArtifactEffectType type)
    {
        return type switch
        {
            ArtifactEffectType.AttackPower => "용사 공격력",
            ArtifactEffectType.CriticalChance => "치명타 확률",
            ArtifactEffectType.CriticalValue => "치명타 피해",
            ArtifactEffectType.GoldGain => "골드 획득량",
            ArtifactEffectType.SpiritDamage => "정령 공격력",
            ArtifactEffectType.SkillDamage => "스킬 피해량",
            ArtifactEffectType.SkillCooldown => "스킬 쿨타임",
            ArtifactEffectType.OfflineReward => "오프라인 보상",
            _ => null
        };
    }

    /// <summary>합산된 확률은 %p로 유지하고 피해를 포함한 비율은 백분율로 표시한다.</summary>
    public static string FormatBonus(ArtifactEffectType type, double bonus)
    {
        bool chance = type == ArtifactEffectType.CriticalChance;
        double amount = chance ? bonus : bonus * 100d;
        string sign = amount == 0d ? "" : type == ArtifactEffectType.SkillCooldown ? "-" : "+";
        string unit = chance ? "%p" : "%";
        return $"{sign}{amount:0.##}{unit}";
    }

    /// <summary>도감과 획득 화면에 공통 단위로 개별 유물의 보유 효과를 표시한다.</summary>
    internal static string CreateEffectText(ArtifactConfig artifactConfig, bool highlight)
    {
        if (artifactConfig.effects == null || artifactConfig.effects.Count == 0)
        {
            return highlight ? "보유 효과 없음" : string.Empty;
        }

        List<string> effectTexts = new();

        foreach (var effect in artifactConfig.effects)
        {
            if (effect == null)
            {
                continue;
            }

            string label = GetEffectName(effect.effectType);
            if (label == null)
            {
                effectTexts.Add("알 수 없는 효과");
                continue;
            }

            string value = FormatBonus(effect.effectType, ArtifactEffect.ToBonus(effect.effectType, effect.value));
            effectTexts.Add(highlight ? $"{label}  <color=#89F5C7>{value}</color>" : $"{label} {value}");
        }

        return highlight && effectTexts.Count == 0 ? "보유 효과 없음" : string.Join("\n", effectTexts);
    }
}

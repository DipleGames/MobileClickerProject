using System;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 해금된 유물에서 합산한 추가 효과를 읽기 전용으로 보관한다.
/// </summary>
public sealed class ArtifactEffectSummary
{
    private readonly Dictionary<ArtifactEffectType, double> _bonuses; // 종류별 추가 효과의 합계다. 0.1은 10% 증가 또는 감소를 뜻한다.

    public double AttackPowerBonus => GetBonus(ArtifactEffectType.AttackPower);
    public double CriticalChanceBonus => GetBonus(ArtifactEffectType.CriticalChance);
    public double CriticalValueBonus => GetBonus(ArtifactEffectType.CriticalValue);
    public double GoldGainBonus => GetBonus(ArtifactEffectType.GoldGain);
    public double SpiritDamageBonus => GetBonus(ArtifactEffectType.SpiritDamage);
    public double SkillDamageBonus => GetBonus(ArtifactEffectType.SkillDamage);
    public double SkillCooldownReduction => GetBonus(ArtifactEffectType.SkillCooldown);
    public double OfflineRewardBonus => GetBonus(ArtifactEffectType.OfflineReward);

    /// <summary>
    /// 매니저가 계산한 합계를 복사해 이후 집계 변경과 독립적인 결과를 만든다.
    /// </summary>
    internal ArtifactEffectSummary(IDictionary<ArtifactEffectType, double> bonuses = null)
    {
        _bonuses = bonuses == null ? new Dictionary<ArtifactEffectType, double>() : new Dictionary<ArtifactEffectType, double>(bonuses);
    }

    /// <summary>
    /// 지정한 종류의 추가 효과 합계를 반환하며 효과가 없으면 0을 반환한다.
    /// </summary>
    public double GetBonus(ArtifactEffectType type)
    {
        return _bonuses.TryGetValue(type, out double bonus) ? bonus : 0d;
    }

    /// <summary>해금된 유물의 유효한 효과만 종류별로 합산한다.</summary>
    internal static ArtifactEffectSummary Calculate(IEnumerable<ArtifactRuntime> artifacts)
    {
        Dictionary<ArtifactEffectType, double> bonuses = new();
        foreach (ArtifactRuntime artifact in artifacts)
        {
            if (!artifact.IsUnlocked || artifact.Config.effects == null)
            {
                continue;
            }

            foreach (ArtifactEffect effect in artifact.Config.effects)
            {
                if (effect == null)
                {
                    continue;
                }

                bonuses.TryGetValue(effect.effectType, out double previousBonus);
                double bonus = previousBonus + effect.value;
                if (!Enum.IsDefined(typeof(ArtifactEffectType), effect.effectType) || effect.value < 0d || double.IsNaN(bonus) || double.IsInfinity(bonus))
                {
                    Debug.LogWarning($"유물 {artifact.Id}의 유효하지 않은 효과를 제외합니다: {effect.effectType}, {effect.value}");
                    continue;
                }

                bonuses[effect.effectType] = bonus;
            }
        }

        return new ArtifactEffectSummary(bonuses);
    }
}

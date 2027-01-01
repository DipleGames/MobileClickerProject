using UnityEngine;
using System;

public enum ArtifactEffectType
{
    AttackPower,
    CriticalChance,
    CriticalValue,
    GoldGain,
    SpiritDamage,
    SkillDamage,
    SkillCooldown,
    OfflineReward
}

[Serializable]
public class ArtifactEffect
{
    public ArtifactEffectType effectType; // 추가 능력치 또는 쿨타임 감소의 종류다.
    public double value; // 0.1은 치명타 확률 +10%p, 치명타 피해 등 다른 효과는 10% 증가·감소다.

    /// <summary>설정 비율을 합산 단위로 바꾼다. 치명타 확률만 퍼센트 포인트를 사용한다.</summary>
    public static double ToBonus(ArtifactEffectType type, double ratio)
    {
        return type == ArtifactEffectType.CriticalChance ? ratio * 100d : ratio;
    }
}

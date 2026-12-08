using UnityEngine;
using System;

public enum ArtifactEffectType
{
    AttackPower,
    CriticalChance,
    CriticalDamage,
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
    public double value; // 0.1은 10% 증가·감소이며 치명타 확률에서는 10%p 추가다.
}

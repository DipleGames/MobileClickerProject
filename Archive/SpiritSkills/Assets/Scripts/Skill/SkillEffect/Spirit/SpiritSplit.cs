using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritSplit")]
public sealed class SpiritSplit : SpiritSkillEffect
{
    public override int HitCount => 12;

    /// <summary>양쪽 분신의 불꽃이 모이는 지점에서 각각 여섯 번 공격한다.</summary>
    protected override void Attack(BigDouble damage)
    {
        StartSummonAttack(damage, new Vector2(-50f, -6f) / 192f);
        StartSummonAttack(damage, new Vector2(50f, -6f) / 192f);
    }
}

using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritBarrage")]
public sealed class SpiritBarrage : SpiritSkillEffect
{
    public override int HitCount => 10;

    /// <summary>정령의 연속 발사를 시작한다.</summary>
    protected override void Attack(BigDouble damage)
    {
        SkillManager.Instance.StartRepeatedAttack(HitCount, 0.1f, i =>
        {
            float arc = (i % 2 == 0 ? 1f : -1f) * (4 - i / 2) * 16f;
            LaunchProjectile(damage, arc: arc);
        });
    }
}

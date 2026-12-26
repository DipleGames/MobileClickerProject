using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritAvatar")]
public sealed class SpiritAvatar : SpiritSkillEffect
{
    public override int HitCount => 6;

    /// <summary>불사조의 부리 위치에서 매초 불꽃을 발사한다.</summary>
    protected override void Attack(BigDouble damage)
    {
        StartSummonAttack(damage, new Vector2(45f, 1f) / 192f);
    }
}

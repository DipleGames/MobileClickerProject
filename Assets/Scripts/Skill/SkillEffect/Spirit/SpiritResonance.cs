using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritResonance")]
public sealed class SpiritResonance : SpiritSkillEffect
{
    public override int HitCount => 5;

    /// <summary>다음 용사 터치 공격을 위해 공명탄의 연출과 피해를 함께 예약한다.</summary>
    protected override void Attack(BigDouble damage)
    {
        Player.Instance.spirit.StartResonance(this, damage);
    }
}

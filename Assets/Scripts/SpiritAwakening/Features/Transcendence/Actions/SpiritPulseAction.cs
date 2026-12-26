using System;
using BreakInfinity;
using UnityEngine;

/// <summary>투사체 없이 픽셀 연출과 함께 한 번 터지거나 지속 피해를 전달한다.</summary>
[Serializable]
public sealed class SpiritPulseAction : SpiritAbilityAction
{
    [SerializeField] private bool _periodic; // 지속 피해는 낙인, 피격 모션과 직격음을 다시 일으키지 않는다.

    internal override bool IsDirectHit => !_periodic;

    /// <summary>한 번에 모은 피해를 모든 타격에 균등하게 나눈다.</summary>
    internal override double CalculateHitMultiplier(int index, float missingHealth)
    {
        return 1d / Count;
    }

    /// <summary>방어와 보호막은 기존 정령 피해 경로에서 한 번만 처리한다.</summary>
    public override void Execute(Monster target, BigDouble damage, int index, SpiritAbilityGraphic effects)
    {
        if (IsDirectHit)
        {
            PlayStrike();
        }
        target.ApplyDamage(DamageRequest.CreateSpiritAbility(damage * CalculateHitMultiplier(index, 0f), IsDirectHit));
    }
}

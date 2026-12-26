using System;
using UnityEngine;

/// <summary>평타를 모아서 발사하고 적중 시 응축된 충격파를 표시한다.</summary>
[Serializable]
public sealed class ChargedAttackTrigger : ISpiritBasicModifier, ISpiritDescriptionSource
{
    [SerializeField, Range(2, 4)] private int _weight = 2; // 응축할 평타 수다.
    [SerializeField] private SpiritManaVisual _visual = new(); // 본체의 대형 탄환과 적중 클립이다.

    /// <summary>실제 발동 설정으로 설명에 포함된 수치를 채운다.</summary>
    public string FormatDescription(string template)
    {
        return template.Replace("{weight}", _weight.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>평타 횟수와 추가 피해율을 한 발에 담는다.</summary>
    public SpiritBasicShot CreateShot(double rate)
    {
        return new SpiritBasicShot(_weight, rate, _visual);
    }

    /// <summary>차지 공격의 준비 입자를 갱신한다.</summary>
    public void UpdateWindup(SpiritAbilityGraphic effects, float progress)
    {
        effects.ShowCharge(progress);
    }

    /// <summary>차지 탄환의 적중 연출만 구독한다.</summary>
    public SpiritAbilityState CreateState()
    {
        return new Impact();
    }

    private sealed class Impact : SpiritAbilityState
    {
        /// <summary>장착 전에 쏜 일반 탄환을 제외하고 충격을 터뜨린다.</summary>
        internal override void HandleHit(in DamageRequest request)
        {
            if (request.BasicHits > 1)
            {
                Owner.Effects?.PlayBurst(Owner.Target, SpiritCue.Charge);
            }
        }
    }
}

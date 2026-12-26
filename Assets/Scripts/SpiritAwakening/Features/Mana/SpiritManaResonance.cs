using System;
using UnityEngine;

/// <summary>영혼의 공명의 각성 조건과 별개로 발사 피해와 연출만 정의한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Resonance")]
public sealed class SpiritManaResonance : SpiritAwakeningFeature
{
    [SerializeField, Min(0f)] private float _damagePercent = 100f; // 치명타 전 정령 일반 공격력에 대한 한 발의 피해율이다.
    [SerializeField] private SpiritManaVisual _visual = new(); // 영혼의 공명 탄과 명중 연출이다.

    public double DamageMultiplier => _damagePercent / 100d;
    public SpiritManaVisual Visual => _visual;
    public override string Description => $"마력 주입 중 탭 공격마다\n{_damagePercent}% 공명탄 발사";

    /// <summary>마력 주입 중 용사 탭 공격마다 영혼의 공명을 사용할 수 있게 한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.Attacks.Resonance = this;
        return null;
    }
}

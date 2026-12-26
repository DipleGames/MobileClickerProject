using System;
using UnityEngine;

/// <summary>마력 분열의 각성 조건과 별개로 발사 피해와 연출만 정의한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Split")]
public sealed class SpiritManaSplit : SpiritAwakeningFeature
{
    [SerializeField, Min(0f)] private float _damagePercent = 150f; // 치명타 전 정령 일반 공격력에 대한 한 발의 피해율이다.
    [SerializeField] private SpiritManaVisual _visual = new(); // 마력 분열 탄과 명중 연출이다.

    internal const int ShotCount = 2; // 방출 한 번에 실제 전투와 전투력에 반영하는 분열탄 수다.
    public double DamageMultiplier => _damagePercent / 100d;
    public SpiritManaVisual Visual => _visual;
    public override string Description => $"방출 시 분열탄 {ShotCount}발 · 각 {_damagePercent}%";

    /// <summary>다음 마력 방출부터 마력 분열을 사용할 수 있게 한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.Attacks.Split = this;
        return null;
    }
}

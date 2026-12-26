using System;
using UnityEngine;

/// <summary>일정 횟수마다 일반 마력 방출을 폭주로 대체한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Mana Overload")]
public sealed class SpiritManaOverload : SpiritAwakeningFeature
{
    [SerializeField, Min(1)] private int _interval = 3; // 폭주에 필요한 방출 횟수다.
    [SerializeField, Min(0f)] private float _damagePercent = 2000f; // 폭주가 대체하는 방출의 최종 피해율이다.
    [SerializeField] private SpiritManaVisual _visual = new(); // 폭주탄과 적중 클립에 사용할 연출이다.

    public int Interval => _interval;
    public double DamageMultiplier => _damagePercent / 100d;
    public SpiritManaVisual Visual => _visual;
    public override string Description => $"방출 {_interval}회마다 {_damagePercent}% 폭발";

    /// <summary>해금 이후의 방출부터 폭주 횟수를 집계한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.EnableOverload(this);
        return null;
    }
}

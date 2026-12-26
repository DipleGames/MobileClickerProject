using System;
using UnityEngine;

/// <summary>마력 방출 후 정령 평타에만 적용할 일시적인 보너스다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Mana Attunement")]
public sealed class SpiritManaAttunement : SpiritAwakeningFeature
{
    [SerializeField, Min(0.01f)] private float _duration = 3f; // 방출할 때마다 갱신되는 지속시간이다.
    [SerializeField, Min(0f)] private float _basicBonusPercent = 30f; // 정령 평타 피해 증가율이다.

    public float Duration => _duration;
    public override string Description => $"방출 시 {_duration}초간 정령 평타 +{_basicBonusPercent}%";

    /// <summary>전투와 전투력 계산에서 주입 강화의 추가 증가율을 마력 주입에 한 번만 더한다.</summary>
    internal double GetBonus(SpiritManaBond bond)
    {
        return _basicBonusPercent / 100d + (bond != null ? bond.ExtraBonus : 0d);
    }

    /// <summary>기존 마력과 방출 횟수를 유지하고 다음 방출부터 마력 주입을 적용한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.Attunement = this;
        return null;
    }
}

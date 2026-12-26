using System;
using UnityEngine;

/// <summary>마력 주입에 더할 정령 평타 피해 증가율을 설정한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Bond")]
public sealed class SpiritManaBond : SpiritAwakeningFeature
{
    [SerializeField, Min(0f)] private float _amount = 20f; // 마력 주입에 더할 정령 평타 피해 증가율이다.

    public double ExtraBonus => _amount / 100d;
    public override string Description => $"마력 주입 효과 +{_amount}%p";

    /// <summary>현재 진행도를 유지한 채 마력 주입에 더할 정령 평타 증가율을 연결한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.Bond = this;
        return null;
    }
}

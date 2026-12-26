using System;
using UnityEngine;

/// <summary>폭주 한 중첩당 정령 평타에만 더할 피해 증가율을 설정한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Unstable")]
public sealed class SpiritUnstableMana : SpiritAwakeningFeature
{
    [SerializeField, Min(0f)] private float _amount = 15f; // 폭주 한 중첩당 정령 평타에만 더할 피해 증가율이다.

    public double BonusPerStack => _amount / 100d;
    public override string Description => $"폭주 중첩당 정령 평타 피해 +{_amount}%";

    /// <summary>현재 진행도를 유지한 채 폭주 한 중첩당 정령 평타에만 더할 피해 증가율을 연결한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.Unstable = this;
        return null;
    }
}

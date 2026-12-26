using System;
using UnityEngine;

/// <summary>정령 평타 적중 시 추가로 회복할 마력을 설정한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Circulation")]
public sealed class SpiritManaCirculation : SpiritAwakeningFeature
{
    [SerializeField, Min(0f)] private float _amount = 1f; // 정령 평타 적중 시 추가로 회복할 마력이다.

    public double ExtraMana => _amount;
    public override string Description => $"정령 평타 적중 시 마력 +{_amount}";

    /// <summary>현재 진행도를 유지한 채 정령 평타 적중 시 추가로 회복할 마력을 연결한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.Circulation = this;
        return null;
    }
}

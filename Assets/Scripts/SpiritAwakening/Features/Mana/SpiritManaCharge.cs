using System;
using UnityEngine;

/// <summary>마력 축적을 시작하고 정령 평타 적중을 현재 전투의 마력에 연결한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Mana Charge")]
public sealed class SpiritManaCharge : SpiritAwakeningFeature
{
    [SerializeField, Min(1)] private int _capacity = 100; // 자동 방출에 필요한 마력이다.
    [SerializeField, Min(0)] private int _initial = 50; // 독립 전투를 시작할 때의 마력이다.
    [SerializeField, Min(0f)] private float _perSecond = 10f; // 전투 중 초당 자연 회복량이다.
    [SerializeField, Min(0f)] private float _perHit = 2f; // 적중한 정령 평타 한 발의 회복량이다.
    [SerializeField, Min(0f)] private float _damagePercent = 500f; // 각성 일반 공격력 대비 방출 피해율이다.
    [SerializeField] private SpiritManaVisual _visual = new(); // 탄과 적중 클립만 빌려 쓸 연출이다.

    public int Capacity => _capacity;
    public int Initial => Mathf.Min(_initial, _capacity);
    public float PerSecond => _perSecond;
    public float PerHit => _perHit;
    public double DamageMultiplier => _damagePercent / 100d;
    public SpiritManaVisual Visual => _visual;
    public override string Description => $"초당 마력 +{_perSecond} · 정령 평타 적중 시 +{_perHit}\n마력 {_capacity} 충전 시 {_damagePercent}% 공격";

    /// <summary>현재 전투 대상의 적중 판정에 정령 마력을 연결하고 해제할 구독을 반환한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        SpiritMana mana = effects.Mana;
        mana.Initialize(this, StageManager.Instance.CurrentMonster);
        return mana;
    }
}

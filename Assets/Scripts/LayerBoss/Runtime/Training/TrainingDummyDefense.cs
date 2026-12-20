using BreakInfinity;
using UnityEngine;

/// <summary>샌드백에 적중한 공격과 저주를 측정하고 체력에 전달되는 피해를 모두 흡수한다.</summary>
public sealed class TrainingDummyDefense : IMonsterDefense
{
    public DamageMeter Meter { get; } = new(); // 이번 소환에서만 사용하는 측정기
    public bool IsCurseImmune => false;

    /// <summary>평타와 스킬이 모두 정상적으로 적중해 저주를 발동할 수 있게 한다.</summary>
    public bool TryBlock(DamageSource source, BigDouble damage)
    {
        return false;
    }

    /// <summary>샌드백에는 보스의 저항이나 피해 배율을 적용하지 않는다.</summary>
    public BigDouble GetDamage(BigDouble damage, DamageSource source)
    {
        return damage;
    }

    /// <summary>직격과 추가 피해가 합쳐진 최종 피해를 한 번만 기록하고 체력을 유지한다.</summary>
    public BigDouble AbsorbDamage(BigDouble damage)
    {
        Meter.Record(damage, Time.timeAsDouble);
        return 0d;
    }
}

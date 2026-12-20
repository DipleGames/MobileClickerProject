using BreakInfinity;

/// <summary>피해 숫자의 표시 방식과 구분해서 방어 판정에 사용하는 공격 출처다.</summary>
public enum DamageSource
{
    HeroBasic,
    SpiritBasic,
    HeroSkill,
    SpiritSkill,
    Curse
}

/// <summary>개별 적이 가질 수 있는 적중 차단, 피해 보정과 보호막을 제공한다.</summary>
public interface IMonsterDefense : IDamageAbsorber
{
    bool IsCurseImmune { get; }

    /// <summary>저주 적중 횟수를 소비하기 전에 공격 자체를 무효화할지 판단한다.</summary>
    bool TryBlock(DamageSource source, BigDouble damage);

    /// <summary>보호막 처리 전 직격과 추가 피해에 해당하는 보정을 각각 적용한다.</summary>
    BigDouble GetDamage(BigDouble damage, DamageSource source);
}

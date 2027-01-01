using BreakInfinity;

/// <summary>피해 숫자의 표시 방식과 구분해서 방어 판정에 사용하는 공격 출처다.</summary>
public enum DamageSource
{
    HeroBasic,
    SpiritBasic,
    HeroSkill,
    Curse,
    SpiritMana,
    SpiritAbility
}

/// <summary>피해 숫자의 색상과 크기를 결정한다.</summary>
public enum DamageType
{
    Attack,
    CriticalAttack,
    SpiritAttack,
    SpiritCriticalAttack,
    Skill
}

/// <summary>공격이 정해진 시점의 수치를 보존한다. 저주 출처도 직격과 지속 피해를 구분한다.</summary>
public readonly struct DamageRequest
{
    public readonly BigDouble Amount; // 대상의 저항과 보호막을 적용하기 전 피해량이다.
    public readonly DamageSource Source; // 방어와 저항을 판정할 공격 출처다.
    public readonly DamageType Type; // 피해 숫자를 표시할 종류다.
    public readonly bool IsDirectHit; // 적중 차단과 낙인 등 직격 효과를 판정할 공격이다.
    public readonly int BasicHits; // 적중 시 마력을 충전할 정령 평타 수다.
    public readonly float DefeatDelay; // 처치 시 마지막 타격 연출을 기다릴 시간이다.

    public bool CanBeBlocked => IsDirectHit || Source == DamageSource.SpiritAbility; // 정령 지속 피해도 영혼 포식의 영향을 받는다.

    /// <summary>타격 시 적용할 출처와 피해, 평타 충전 횟수를 묶는다.</summary>
    private DamageRequest(BigDouble amount, DamageSource source, DamageType type, bool isDirectHit,
        float defeatDelay = 0f, int basicHits = 0)
    {
        BasicHits = basicHits;
        Amount = amount;
        Source = source;
        Type = type;
        IsDirectHit = isDirectHit;
        DefeatDelay = defeatDelay;
    }

    /// <summary>균열 보상은 평타 방어력과 보호막을 거치되 별도 직격, 치명타, 저주를 발생시키지 않는다.</summary>
    public static DamageRequest CreateRiftBonus(BigDouble amount)
    {
        return new DamageRequest(amount, DamageSource.HeroBasic, DamageType.Attack, false);
    }

    /// <summary>용사 검기에 발사 시점의 치명타 표시와 평타 출처를 기록한다.</summary>
    public static DamageRequest CreateHeroAttack(BigDouble amount, bool critical)
    {
        DamageType type = critical ? DamageType.CriticalAttack : DamageType.Attack;
        return new DamageRequest(amount, DamageSource.HeroBasic, type, true);
    }

    /// <summary>치명타 여부와 발사 시 응축한 평타 수를 기록한다.</summary>
    public static DamageRequest CreateSpiritProjectile(BigDouble amount, bool critical, int hits = 1)
    {
        DamageType type = critical ? DamageType.SpiritCriticalAttack : DamageType.SpiritAttack;
        return new DamageRequest(amount, DamageSource.SpiritBasic, type, true, basicHits: hits);
    }

    /// <summary>마력 방출과 폭주는 정령 직격이지만 평타 마력을 재충전하거나 스킬 저항을 받지 않는다.</summary>
    public static DamageRequest CreateManaRelease(BigDouble amount)
    {
        return new DamageRequest(amount, DamageSource.SpiritMana, DamageType.SpiritAttack, true);
    }

    /// <summary>초월 공격은 평타 적립에서 제외하고 화상은 직격 효과도 발동하지 않는다.</summary>
    public static DamageRequest CreateSpiritAbility(BigDouble amount, bool direct = true)
    {
        return new DamageRequest(amount, DamageSource.SpiritAbility, DamageType.SpiritAttack, direct);
    }

    /// <summary>스킬 직격의 출처와 처치 후 연출 시간을 기록한다.</summary>
    public static DamageRequest CreateSkill(BigDouble amount, DamageSource source = DamageSource.HeroSkill, float defeatDelay = 0f)
    {
        return new DamageRequest(amount, source, DamageType.Skill, true, defeatDelay);
    }

    /// <summary>맹독과 출혈은 저주 저항을 적용하되 새 직격을 일으키지 않는다.</summary>
    public static DamageRequest CreateCurseTick(BigDouble amount)
    {
        return new DamageRequest(amount, DamageSource.Curse, DamageType.Skill, false);
    }
}

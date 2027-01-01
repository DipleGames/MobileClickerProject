using BreakInfinity;

/// <summary>공격 시점에 전달받은 수치로 용사, 정령, 스킬의 피해를 계산한다.</summary>
public static class DamageCalculator
{
    /// <summary>용사 평타를 최소 1로 보정한 뒤 치명타와 최종 피해 배율을 순서대로 적용한다.</summary>
    public static BigDouble CalculateBasicAttackDamage(
        BigDouble attackPower,
        double rageMultiplier,
        BigDouble criticalMultiplier,
        double finalDamageMultiplier)
    {
        BigDouble damage = BigDouble.Max(1d, attackPower * rageMultiplier);
        return ApplyFinalDamage(damage * criticalMultiplier, finalDamageMultiplier);
    }

    /// <summary>정령 평타·마력탄·초월의 공통 피해에 각성 배율과 최종 피해 배율을 적용한다.</summary>
    public static BigDouble CalculateSpiritDamage(
        BigDouble attackPower,
        double awakeningMultiplier,
        double finalDamageMultiplier)
    {
        return ApplyFinalDamage(attackPower * awakeningMultiplier, finalDamageMultiplier);
    }

    /// <summary>스킬 계수와 주문력에 유물 보너스와 최종 피해 배율을 적용한다.</summary>
    public static BigDouble CalculateSkillDamage(
        BigDouble skillMultiplier,
        BigDouble abilityPower,
        double skillDamageBonus,
        double finalDamageMultiplier)
    {
        BigDouble damage = skillMultiplier * abilityPower * (1d + skillDamageBonus);
        return ApplyFinalDamage(damage, finalDamageMultiplier);
    }

    /// <summary>공격별 피해 또는 전투력 계산에서 합산한 초당 피해에 최종 피해 배율을 곱한다.</summary>
    public static BigDouble ApplyFinalDamage(BigDouble damage, double finalDamageMultiplier)
    {
        return damage * finalDamageMultiplier;
    }
}

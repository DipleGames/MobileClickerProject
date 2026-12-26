using BreakInfinity;

/// <summary>공격 시점에 전달받은 수치로 용사, 정령, 스킬의 피해를 계산한다.</summary>
public static class DamageCalculator
{
    /// <summary>기본 탭 피해를 최소 1로 보정한 뒤 치명타 배율이 있으면 큰 수 범위를 유지해 곱한다.</summary>
    public static BigDouble CalculateBasicAttackDamage(
        BigDouble attackPower, double rageMultiplier = 1, double defense = 1, BigDouble? criticalMultiplier = null)
    {
        BigDouble damage = BigDouble.Max(1d, attackPower * rageMultiplier / defense);
        return damage * (criticalMultiplier ?? BigDouble.One);
    }

    /// <summary>발사 시점의 정령 공격력과 치명타 배율을 큰 수 범위에서 곱한다.</summary>
    public static BigDouble CalculateSpiritDamage(BigDouble attackPower, BigDouble criticalMultiplier)
    {
        return attackPower * criticalMultiplier;
    }

    /// <summary>주문력 또는 정령 공격력에 강화된 스킬 계수와 유물의 추가 피해를 적용한다.</summary>
    public static BigDouble CalculateSkillDamage(BigDouble skillMultiplier, BigDouble abilityPower, double skillDamageBonus)
    {
        return skillMultiplier * abilityPower * (1d + skillDamageBonus);
    }
}

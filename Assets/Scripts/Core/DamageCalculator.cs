using BreakInfinity;

/// <summary>공격 시점에 전달받은 수치로 용사, 정령, 스킬의 피해를 계산한다.</summary>
public static class DamageCalculator
{
    /// <summary>별도 배율이 없으면 기본 탭 피해를 계산하고 최소 피해 1을 보장한 뒤 치명타를 반영한다.</summary>
    public static BigDouble CalculateBasicAttackDamage(BigDouble attackPower, double rageMultiplier = 1, double defense = 1, double criticalMultiplier = 1)
    {
        BigDouble damage = BigDouble.Max(1d, attackPower * rageMultiplier / defense);
        return damage * criticalMultiplier;
    }

    /// <summary>정령 공격력에 발사 시점의 치명타 배율을 곱한다.</summary>
    public static BigDouble CalculateSpiritDamage(BigDouble attackPower, double criticalMultiplier)
    {
        return attackPower * criticalMultiplier;
    }

    /// <summary>주문력 또는 정령 공격력에 강화된 스킬 계수와 유물의 추가 피해를 적용한다.</summary>
    public static BigDouble CalculateSkillDamage(BigDouble skillMultiplier, BigDouble abilityPower, double skillDamageBonus)
    {
        return skillMultiplier * abilityPower * (1d + skillDamageBonus);
    }
}

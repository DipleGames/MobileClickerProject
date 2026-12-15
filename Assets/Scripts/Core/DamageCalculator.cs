using System;

/// <summary>공격 시점에 전달받은 수치로 용사, 정령, 스킬의 피해를 계산한다.</summary>
public static class DamageCalculator
{
    /// <summary>분노와 방어력을 반영한 일반 공격에 최소 피해 1을 보장한 뒤 치명타 배율을 곱한다.</summary>
    public static double CalculateBasicAttackDamage(double attackPower, double rageMultiplier, double defense, double criticalMultiplier)
    {
        double damage = Math.Max(1d, attackPower * rageMultiplier / defense);
        return damage * criticalMultiplier;
    }

    /// <summary>정령 공격력에 발사 시점의 치명타 배율을 곱한다.</summary>
    public static double CalculateSpiritDamage(double attackPower, double criticalMultiplier)
    {
        return attackPower * criticalMultiplier;
    }

    /// <summary>스킬 배율과 주문력에 스킬 레벨과 유물의 추가 피해를 반영한다.</summary>
    public static double CalculateSkillDamage(double skillMultiplier, double abilityPower, int skillLevel, double skillDamageBonus)
    {
        return skillMultiplier * abilityPower * skillLevel * (1d + skillDamageBonus);
    }
}

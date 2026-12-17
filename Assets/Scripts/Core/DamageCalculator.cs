using System;

/// <summary>공격 시점에 전달받은 수치로 용사, 정령, 스킬의 피해를 계산한다.</summary>
public static class DamageCalculator
{
    /// <summary>0% 이하와 100% 이상에서는 난수를 사용하지 않고 치명타를 판정한다.</summary>
    public static bool RollCriticalChance(double chance)
    {
        return chance > 0 && (chance >= 100 || UnityEngine.Random.value < chance / 100);
    }

    /// <summary>별도 배율이 없으면 기본 탭 피해를 계산하고 최소 피해 1을 보장한 뒤 치명타를 반영한다.</summary>
    public static double CalculateBasicAttackDamage(
        double attackPower, double rageMultiplier = 1, double defense = 1, double criticalMultiplier = 1)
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

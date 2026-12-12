using UnityEngine;
using System;

// 바로 연산 로직을 사용하기위해 static 키워드 사용
public static class DamageCalculator
{
    /// <summary>분노와 방어력을 반영한 기본 피해에 공격당 한 번 치명타를 판정해 배율을 적용한다.</summary>
    public static double CalculateDamage(double attackPower, bool isCritical, double defense)
    {
        double damage = Math.Max(1d, attackPower * RageClickManager.Instance.RageGaugeMultiplier / defense);

        if(isCritical)
        {
            damage *= CriticalValueManager.Instance.CurrentValue;
        }

        return damage;
    }
}

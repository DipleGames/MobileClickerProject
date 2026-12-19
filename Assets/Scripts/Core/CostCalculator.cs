using System;

/// <summary>용사·정령 스탯과 스킬의 강화 비용을 계산한다.</summary>
public static class CostCalculator
{
    /// <summary>1레벨 기본 비용에 레벨당 고정 증가량을 더하고 최종 비용을 올림한다.</summary>
    public static double CalculateLinearCost(double baseCost, double increasePerLevel, int level)
    {
        return Math.Ceiling(StatCalculator.CalculateLinearValue(baseCost, increasePerLevel, level));
    }

    /// <summary>현재 레벨의 지수 성장 비용을 골드 단위로 올림한다.</summary>
    public static double CalculateExponentialCost(double baseCost, double multiplier, int level)
    {
        return Math.Ceiling(StatCalculator.CalculateExponentialValue(baseCost, multiplier, level));
    }
}

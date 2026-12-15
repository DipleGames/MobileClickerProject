using System;

/// <summary>용사와 정령의 스탯 강화 비용을 계산한다.</summary>
public static class CostCalculator
{
    /// <summary>1레벨 기본 비용에 레벨당 고정 증가량을 더하고 최종 비용을 올림한다.</summary>
    public static double CalculateLinearCost(double baseCost, double increasePerLevel, int level)
    {
        return Math.Ceiling(StatCalculator.CalculateLinearValue(baseCost, increasePerLevel, level));
    }

    /// <summary>1레벨 기본 비용에 레벨별 증가 배율을 누적 적용하고 최종 비용을 올림한다.</summary>
    public static double CalculateExponentialCost(double baseCost, double multiplier, int level)
    {
        return Math.Ceiling(StatCalculator.CalculateExponentialValue(baseCost, multiplier, level));
    }
}

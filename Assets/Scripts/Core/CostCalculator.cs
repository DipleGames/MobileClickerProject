using BreakInfinity;

/// <summary>용사·정령 스탯과 스킬의 강화 비용을 계산한다.</summary>
public static class CostCalculator
{
    /// <summary>현재 레벨의 지수 성장 비용을 골드 단위로 올림한다.</summary>
    public static BigDouble CalculateExponentialCost(double baseCost, double multiplier, int level)
    {
        return BigDouble.Ceiling(StatCalculator.CalculateExponentialValue(baseCost, multiplier, level));
    }
}

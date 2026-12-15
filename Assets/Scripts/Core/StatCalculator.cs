using System;

/// <summary>설정값과 레벨로 선형 또는 지수 성장 수치를 계산한다.</summary>
public static class StatCalculator
{
    /// <summary>기준 레벨부터 레벨당 증가량을 더한다. 드롭 확률은 0레벨을 기준으로 한다.</summary>
    public static float CalculateLinearValue(float baseValue, float increasePerLevel, int level, int baseLevel = 1)
    {
        return baseValue + increasePerLevel * (level - baseLevel);
    }

    /// <summary>큰 비용도 double 정밀도를 유지하며 기준 레벨부터 레벨당 증가량을 더한다.</summary>
    public static double CalculateLinearValue(double baseValue, double increasePerLevel, int level, int baseLevel = 1)
    {
        return baseValue + increasePerLevel * (level - baseLevel);
    }

    /// <summary>1레벨 기본값에 레벨별 성장 또는 감소 배율을 누적 적용한다.</summary>
    public static double CalculateExponentialValue(double baseValue, double multiplier, int level)
    {
        return baseValue * Math.Pow(multiplier, level - 1);
    }
}

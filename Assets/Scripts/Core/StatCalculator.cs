using System;

/// <summary>설정값과 레벨로 선형 또는 지수 성장 수치를 계산한다.</summary>
public static class StatCalculator
{
    /// <summary>기준 레벨부터 레벨당 고정 증가량을 더한다.</summary>
    public static float CalculateLinearValue(float baseValue, float increasePerLevel, int level, int baseLevel = 1)
    {
        return baseValue + increasePerLevel * (level - baseLevel);
    }

    /// <summary>큰 비용도 double 정밀도를 유지하며 기준 레벨부터 레벨당 증가량을 더한다.</summary>
    public static double CalculateLinearValue(double baseValue, double increasePerLevel, int level, int baseLevel = 1)
    {
        return baseValue + increasePerLevel * (level - baseLevel);
    }

    /// <summary>1레벨과 마지막 레벨의 수치를 포함해 두 값 사이를 균등하게 나눈다.</summary>
    public static double CalculateCappedValue(double first, double last, int level, int maxLevel)
    {
        if (level <= 1 || maxLevel <= 1)
        {
            return first;
        }

        if (level >= maxLevel)
        {
            return last;
        }

        return first + (last - first) * (level - 1d) / (maxLevel - 1);
    }

    /// <summary>1레벨 기본값에 레벨이 오를 때마다 성장 배율을 복리로 적용한다.</summary>
    public static double CalculateExponentialValue(double baseValue, double multiplier, int level)
    {
        return baseValue * Math.Pow(multiplier, level - 1);
    }
}

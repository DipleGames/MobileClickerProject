using System;

/// <summary>전투 판정과 기대값 계산에 사용하는 백분율을 같은 기준으로 처리한다.</summary>
public static class Probability
{
    /// <summary>백분율을 난수 비교와 기대값 계산에 쓰는 0~1 비율로 바꾼다.</summary>
    public static double ToRatio(double percent)
    {
        return Math.Clamp(percent / 100d, 0d, 1d);
    }

    /// <summary>0% 이하는 항상 실패하고 100% 이상은 항상 성공하며 그 사이에서만 난수를 뽑는다.</summary>
    public static bool RollPercent(double percent)
    {
        return percent >= 100d || (percent > 0d && UnityEngine.Random.value < ToRatio(percent));
    }
}

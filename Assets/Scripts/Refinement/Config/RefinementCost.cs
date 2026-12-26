using BreakInfinity;

/// <summary>게임과 밸런스 도구가 공유하는 재련 가격 규칙이다.</summary>
public static class RefinementCost
{
    /// <summary>최고 기록의 기본 드롭액에 계층별 재련 효율을 단리로 반영하고 골드 단위로 내린다.</summary>
    public static BigDouble Calculate(BigDouble baseGold, int clearedLayers, double efficiencyPerLayer)
    {
        double efficiency = 1d + clearedLayers * efficiencyPerLayer;
        return BigDouble.Max(1d, BigDouble.Floor(baseGold / efficiency));
    }
}

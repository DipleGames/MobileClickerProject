using BreakInfinity;
using System;

/// <summary>게임과 밸런스 시뮬레이터가 스테이지 번호만으로 같은 체력을 계산하는 데 쓰는 성장 설정이다.</summary>
public struct StageHealthScaling
{
    public double FirstLayerGrowth; // 첫 계층에서 한 스테이지 진행할 때의 배율
    public double FirstRegionBossFactor; // 첫 계층의 지역 보스 배율
    public double LayerTransition; // 계층을 넘어갈 때 스테이지 성장 대신 적용할 배율
    public double LaterLayerGrowth; // 두 번째 계층부터 계층 안에서 진행할 때의 배율
    public double LaterRegionBossFactor; // 두 번째 계층부터 적용할 지역 보스 배율

    /// <summary>지역 보스에만 적용할 배율을 현재 계층에서 선택한다.</summary>
    public double GetRegionBossFactor(int stage)
    {
        return stage <= StageProgression.StagesPerLayer ? FirstRegionBossFactor : LaterRegionBossFactor;
    }

    /// <summary>계층 안의 성장과 돌파 배율을 큰 수로 누적한 뒤 몬스터별 배율을 적용한다.</summary>
    public BigDouble CalculateHealth(int stage, double baseHealth, double monsterFactor = 1d)
    {
        int firstLayerSteps = Math.Min(stage, StageProgression.StagesPerLayer) - 1;
        BigDouble health = baseHealth * BigDouble.Pow(FirstLayerGrowth, (long)firstLayerSteps);
        int clearedLayers = StageProgression.GetClearedLayerCount(stage);
        if (clearedLayers > 0)
        {
            // 50 → 51처럼 계층을 넘는 구간은 스테이지 성장 횟수에서 뺀다.
            int withinLayerSteps = stage - StageProgression.StagesPerLayer - clearedLayers;
            health *= BigDouble.Pow(LayerTransition, (long)clearedLayers) * BigDouble.Pow(LaterLayerGrowth, (long)withinLayerSteps);
        }

        return health * monsterFactor;
    }
}

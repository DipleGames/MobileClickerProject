using BreakInfinity;
using System;

/// <summary>최고 도달 스테이지에서 드롭 한 번에 지급할 기본 골드를 계산한다.</summary>
public struct StageGoldScaling
{
    public double BaseGold; // 1스테이지에서 지급할 골드
    public double StageMultiplier; // 같은 계층 안에서 한 단계 오를 때의 배율
    public double SecondLayerMultiplier; // 2계층 안에서만 사용하는 단계별 배율
    public double[] LayerEntryMultipliers; // 2계층 진입부터 순서대로 적용하며 마지막 배율은 반복한다.

    /// <summary>계층 진입을 일반 성장 횟수에서 빼고, 2계층 안의 성장과 돌파 보상을 각각 누적한다.</summary>
    public BigDouble CalculateGold(int highestStage)
    {
        int stage = Math.Max(1, highestStage);
        int clearedLayers = StageProgression.GetClearedLayerCount(stage);
        const int layerSize = StageProgression.StagesPerLayer;

        // 51은 계층 진입이고 52~100에서만 2계층 성장률을 적용한다.
        int secondLayerSteps = Math.Clamp(stage - layerSize - 1, 0, layerSize - 1);
        int regularSteps = stage - 1 - clearedLayers - secondLayerSteps;
        BigDouble gold = BaseGold * BigDouble.Pow(StageMultiplier, (long)regularSteps);
        gold *= BigDouble.Pow(SecondLayerMultiplier, (long)secondLayerSteps);

        if (clearedLayers == 0)
        {
            return gold;
        }

        if (LayerEntryMultipliers == null || LayerEntryMultipliers.Length == 0)
        {
            return gold * BigDouble.Pow(StageMultiplier, (long)clearedLayers);
        }

        int entries = Math.Min(clearedLayers, LayerEntryMultipliers.Length - 1);
        for (int i = 0; i < entries; i++)
        {
            gold *= LayerEntryMultipliers[i];
        }

        double repeatMultiplier = LayerEntryMultipliers[LayerEntryMultipliers.Length - 1];
        return gold * BigDouble.Pow(repeatMultiplier, (long)clearedLayers - entries);
    }
}

using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(fileName = "DropConfig", menuName = "Config/Stat/Player/DropConfig")]
public class DropConfig : PlayerStatConfig
{
    [Range(0, 100)] public float baseProb = 15f; // 1레벨 골드 드롭 확률이다.
    [Range(0, 100)] public float maxChance = 50f; // 외부 보정을 제외한 최종 강화 확률이다.
    [Min(2)] public int maxLevel = 500; // 마지막으로 도달할 수 있는 강화 레벨이다.

    [Header("최고 도달 스테이지별 드롭 골드")]
    [Min(1)] public double baseGold = 50d; // 1스테이지에서 드롭 한 번에 지급할 골드다.
    [Min(1)] public double stageGoldMultiplier = 1.18d; // 2계층을 제외한 계층 내 스테이지별 배율이다.
    [Min(1)] public double secondLayerGoldMultiplier = 1.16d; // 2계층 진입 후 52~100스테이지에 적용하는 배율이다.
    [Tooltip("2계층 진입부터 스테이지 성장 대신 적용합니다. 마지막 배율은 이후 계층에서도 반복합니다.")]
    [Min(1)] public double[] layerEntryGoldMultipliers = { 1.2d, 6d, 6d, 6.5d, 6.5d, 8d }; // 계층 돌파 순서별 골드 배율이다.

    public override int MaxLevel => maxLevel;

    /// <summary>전투와 오프라인 보상에 사용할 스테이지별 골드 설정을 반환한다.</summary>
    public StageGoldScaling GetGoldScaling()
    {
        return new StageGoldScaling
        {
            BaseGold = baseGold,
            StageMultiplier = stageGoldMultiplier,
            SecondLayerMultiplier = secondLayerGoldMultiplier,
            LayerEntryMultipliers = layerEntryGoldMultipliers
        };
    }

    /// <summary>골드 드롭 확률을 1레벨부터 설정된 상한까지 선형으로 계산한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateCappedValue(baseProb, maxChance, level, MaxLevel);
    }
}

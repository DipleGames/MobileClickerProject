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
    [Min(1)] public double stageGoldMultiplier = 1.15d; // 1계층과 3계층 이후의 스테이지별 골드 배율이다.
    [Min(1)] public double secondLayerGoldMultiplier = 1.14d; // 2계층 진입 후 52~100스테이지에 적용하는 배율이다.
    [Tooltip("2계층 진입부터 스테이지 성장 대신 적용합니다. 마지막 배율은 이후 계층에서도 반복합니다.")]
    [Min(1)] public double[] layerEntryGoldMultipliers = { 1.2d, 6d, 6d, 6.5d, 6.5d, 8d }; // 계층 돌파 순서별 골드 배율이다.
    [Tooltip("샌드백 훈련 시 일반 드롭 금액의 지급 비율입니다. 0.5는 50%입니다.")]
    [Range(0f, 1f)] public float trainingGoldMultiplier = 0.5f; // 샌드백을 탭해 획득한 골드에만 적용한다.

    public override int MaxLevel => maxLevel;

    /// <summary>스테이지별 기본 골드 설정과 샌드백 드롭 전용 배율을 반환한다.</summary>
    public StageGoldScaling GetGoldScaling()
    {
        return new StageGoldScaling
        {
            BaseGold = baseGold,
            StageMultiplier = stageGoldMultiplier,
            SecondLayerMultiplier = secondLayerGoldMultiplier,
            LayerEntryMultipliers = layerEntryGoldMultipliers,
            TrainingGoldMultiplier = trainingGoldMultiplier
        };
    }

    /// <summary>골드 드롭 확률을 1레벨부터 설정된 상한까지 선형으로 계산한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateCappedValue(baseProb, maxChance, level, MaxLevel);
    }
}

using UnityEngine;

[CreateAssetMenu(fileName = "SpiritAttackIntervalConfig", menuName = "Config/Stat/Spirit/SpiritAttackIntervalConfig")]
public class SpiritAttackIntervalConfig : SpiritStatConfig
{
    [Min(0.1f)] public float baseInterval = 3f; // 정령의 1레벨 공격 간격(초)이다.
    [Min(0.01f)] public float minimumInterval = 0.3f; // 축복 적용 후 최소 공격 간격(초)이다.
    [Min(1)] public int maxLevel = 100; // 강화로 도달할 수 있는 최대 레벨이다.

    public override int MaxLevel => maxLevel;

    /// <summary>1레벨의 기본 간격부터 최대 레벨의 최소 간격까지 선형으로 줄인다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateCappedValue(baseInterval, minimumInterval, level, MaxLevel);
    }
}

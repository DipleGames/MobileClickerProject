using UnityEngine;

[CreateAssetMenu(fileName = "SpiritAttackIntervalConfig", menuName = "Config/Stat/Spirit/SpiritAttackIntervalConfig")]
public class SpiritAttackIntervalConfig : SpiritStatConfig
{
    [Min(0.1f)] public float baseInterval = 3f; // 정령의 1레벨 공격 간격(초)이다.
    [Range(0.01f, 1f)] public float intervalMultiplier = 0.95f; // 레벨마다 적용하는 간격 배율이다.
    [Min(0.01f)] public float minimumInterval = 0.1f; // 축복 적용 후 최소 공격 간격(초)이다.
    [Min(1)] public int maxLevel = 101; // 강화로 도달할 수 있는 최대 레벨이다.

    /// <summary>정령 공격 간격의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseInterval, intervalMultiplier, level);
    }
}

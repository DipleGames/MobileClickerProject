using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(fileName = "SpiritCriticalChanceConfig", menuName = "Config/Stat/Spirit/SpiritCriticalChanceConfig")]
public class SpiritCriticalChanceConfig : SpiritStatConfig
{
    [Range(0, 100)] public float baseChance = 5f; // 1레벨 정령 치명타 확률이다.
    [Range(0, 100)] public float maxChance = 80f; // 외부 보정을 제외한 최종 강화 확률이다.
    [Min(2)] public int maxLevel = 200; // 마지막으로 도달할 수 있는 강화 레벨이다.

    public override int MaxLevel => maxLevel;

    /// <summary>정령 치명타 확률을 1레벨부터 설정된 상한까지 선형으로 계산한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateCappedValue(baseChance, maxChance, level, MaxLevel);
    }
}

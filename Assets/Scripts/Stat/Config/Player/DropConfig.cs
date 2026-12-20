using UnityEngine;

[CreateAssetMenu(fileName = "DropConfig", menuName = "Config/Stat/Player/DropConfig")]
public class DropConfig : PlayerStatConfig
{
    [Range(0, 100)] public float baseProb = 5f; // 1레벨 골드 드롭 확률이다.
    [Range(0, 100)] public float maxChance = 50f; // 외부 보정을 제외한 최종 강화 확률이다.
    [Min(2)] public int maxLevel = 500; // 마지막으로 도달할 수 있는 강화 레벨이다.

    public override int MaxLevel => maxLevel;

    /// <summary>골드 드롭 확률을 1레벨부터 설정된 상한까지 선형으로 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateCappedValue(baseProb, maxChance, level, MaxLevel);
    }
}

using UnityEngine;

[CreateAssetMenu(fileName = "CriticalChanceConfig", menuName = "Config/Stat/Player/CriticalChanceConfig")]
public class CriticalChanceConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseChance = 5f;

    [Min(0)]
    public float chanceBonus = 0.5f;

    /// <summary>치명타 확률의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateLinearValue(baseChance, chanceBonus, level);
    }
}

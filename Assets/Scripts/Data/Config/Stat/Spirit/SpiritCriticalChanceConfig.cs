using UnityEngine;

[CreateAssetMenu(fileName = "SpiritCriticalChanceConfig", menuName = "Config/Stat/Spirit/SpiritCriticalChanceConfig")]
public class SpiritCriticalChanceConfig : SpiritStatConfig
{
    [Min(0)]
    public float baseChance = 5f;

    [Min(0)]
    public float chanceBonus = 0.5f;

    /// <summary>정령 치명타 확률의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateLinearValue(baseChance, chanceBonus, level);
    }
}

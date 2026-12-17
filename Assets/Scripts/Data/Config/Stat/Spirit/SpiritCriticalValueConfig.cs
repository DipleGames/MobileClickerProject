using UnityEngine;

[CreateAssetMenu(fileName = "SpiritCriticalValueConfig", menuName = "Config/Stat/Spirit/SpiritCriticalValueConfig")]
public class SpiritCriticalValueConfig : SpiritStatConfig
{
    [Min(0)]
    public float baseValue = 1.5f;

    [Min(0)]
    public float valueBonus = 0.02f;

    /// <summary>정령 치명타 피해 배율의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateLinearValue(baseValue, valueBonus, level);
    }
}

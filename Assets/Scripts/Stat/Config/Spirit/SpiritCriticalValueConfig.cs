using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(fileName = "SpiritCriticalValueConfig", menuName = "Config/Stat/Spirit/SpiritCriticalValueConfig")]
public class SpiritCriticalValueConfig : SpiritStatConfig
{
    [Min(0)]
    public float baseValue = 1.5f;

    [Tooltip("레벨당 치명타 피해 증가율입니다. 0.02이면 강화할 때마다 직전 배율의 2%만큼 증가합니다.")]
    [Min(0)] public double valueBonus = 0.02d; // 정령 치명타 피해에 적용하는 레벨당 복리 증가율이다.

    /// <summary>1레벨 기본 배율에 정령의 치명타 피해 증가율을 강화 횟수만큼 복리로 적용한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseValue, 1d + valueBonus, level);
    }
}

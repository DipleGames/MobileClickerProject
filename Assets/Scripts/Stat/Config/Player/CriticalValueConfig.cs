using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(fileName = "CriticalValueConfig", menuName = "Config/Stat/Player/CriticalValueConfig")]
public class CriticalValueConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseValue = 1.5f;

    [Min(0)]
    public float valueBonus = 0.03f; // 레벨마다 용사 치명타 피해 배율에 더하는 값이다.

    /// <summary>치명타 피해 배율의 레벨별 수치를 계산한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateLinearValue(baseValue, valueBonus, level);
    }
}

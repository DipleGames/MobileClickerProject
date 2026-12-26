using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(fileName = "SpiritAttackPowerConfig", menuName = "Config/Stat/Spirit/SpiritAttackPowerConfig")]
public class SpiritAttackPowerConfig : SpiritStatConfig
{
    [Min(0)] public double baseAttackPower = 100d; // 1레벨 정령 공격력이다.
    [Min(1)] public double attackMultiplier = 1.05d; // 레벨당 정령 공격력 성장 배율이다.

    /// <summary>정령 공격력에 레벨별 성장 배율을 적용한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseAttackPower, attackMultiplier, level);
    }
}

using UnityEngine;

[CreateAssetMenu(fileName = "SpiritAttackPowerConfig", menuName = "Config/Stat/Spirit/SpiritAttackPowerConfig")]
public class SpiritAttackPowerConfig : SpiritStatConfig
{
    [Min(0)] public double baseAttackPower = 10d; // 정령의 1레벨 공격력이다.
    [Min(1)] public float attackMultiplier = 1.1f; // 레벨마다 적용하는 공격력 배율이다.

    /// <summary>정령 공격력의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseAttackPower, attackMultiplier, level);
    }
}

using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(fileName = "AttackConfig", menuName = "Config/Stat/Player/AttackConfig")]
public class AttackConfig : PlayerStatConfig
{
    [Min(0)] public double baseAttack = 100d; // 1레벨 용사 공격력이다.

    [Min(1)] public double attackMultiplier = 1.05d; // 레벨당 용사 공격력 성장 배율이다.

    /// <summary>용사 공격력에 레벨별 성장 배율을 적용한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseAttack, attackMultiplier, level);
    }
}

using UnityEngine;

[CreateAssetMenu(fileName = "AttackConfig", menuName = "Config/Stat/Player/AttackConfig")]
public class AttackConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseAttack = 10f;

    [Min(1)]
    public float attackMultiplier = 1.08f;

    /// <summary>용사 공격력의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseAttack, attackMultiplier, level);
    }
}

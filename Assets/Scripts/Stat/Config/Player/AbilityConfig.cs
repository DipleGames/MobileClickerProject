using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(fileName = "AbilityConfig", menuName = "Config/Stat/Player/AbilityConfig")]
public class AbilityConfig : PlayerStatConfig
{
    [Min(0)] public double baseAbility = 100d; // 1레벨 주문력이다.

    [Min(1)] public double abilityMultiplier = 1.05d; // 레벨당 주문력 성장 배율이다.

    /// <summary>주문력에 레벨별 성장 배율을 적용한다.</summary>
    public override BigDouble CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseAbility, abilityMultiplier, level);
    }
}

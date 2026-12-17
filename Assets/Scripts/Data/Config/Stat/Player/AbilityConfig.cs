using UnityEngine;

[CreateAssetMenu(fileName = "AbilityConfig", menuName = "Config/Stat/Player/AbilityConfig")]
public class AbilityConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseAbility = 50f;

    [Min(1)]
    public float abilityMultiplier = 1.15f;

    /// <summary>주문력의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateExponentialValue(baseAbility, abilityMultiplier, level);
    }
}

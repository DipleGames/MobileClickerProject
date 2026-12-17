using UnityEngine;

[CreateAssetMenu(fileName = "DropConfig", menuName = "Config/Stat/Player/DropConfig")]
public class DropConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseProb = 1f;

    [Min(1)]
    public float dropProbBonus = 0.1f;

    /// <summary>드롭 확률의 레벨별 수치를 계산한다.</summary>
    public override double CalculateLevelValue(int level)
    {
        return StatCalculator.CalculateLinearValue(baseProb, dropProbBonus, level, 0);
    }
}

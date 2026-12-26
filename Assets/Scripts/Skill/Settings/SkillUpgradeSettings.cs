using BreakInfinity;
using System;

[Serializable]
public class SkillUpgradeSettings
{
    public double baseUpgradeCost = 10d; // 레벨 1에서 첫 강화에 필요한 골드다.
    public double upgradeCostMultiplier = 1.2d; // 스킬 레벨당 강화 비용 성장 배율이다.
    public int maxLevel; // 최대 레벨이며 0 이하는 제한을 두지 않는다.

    /// <summary>
    /// 현재 레벨과 성장 배율로 다음 강화 비용을 계산하고 골드 단위로 올림한다.
    /// </summary>
    public bool TryGetUpgradeCost(int currentLevel, out BigDouble upgradeCost)
    {
        upgradeCost = 0d;
        if (currentLevel < 1 || (maxLevel > 0 && currentLevel >= maxLevel) ||
            double.IsNaN(baseUpgradeCost) || double.IsInfinity(baseUpgradeCost) || baseUpgradeCost < 0d ||
            double.IsNaN(upgradeCostMultiplier) || double.IsInfinity(upgradeCostMultiplier) || upgradeCostMultiplier < 1d)
        {
            return false;
        }

        upgradeCost = CostCalculator.CalculateExponentialCost(baseUpgradeCost, upgradeCostMultiplier, currentLevel);
        if (BigDouble.IsNaN(upgradeCost) || BigDouble.IsInfinity(upgradeCost))
        {
            upgradeCost = 0d;
            return false;
        }

        return true;
    }
}

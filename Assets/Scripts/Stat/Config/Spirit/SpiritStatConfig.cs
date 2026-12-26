using UnityEngine;

public abstract class SpiritStatConfig : UpgradeableConfig
{
    [Min(0)] public double baseUpgradeCost = 100d; // 첫 강화에 필요한 골드다.
    [Min(1)] public double upgradeCostMultiplier = 1.02d; // 레벨당 강화 비용 성장 배율이다.

    public override double BaseUpgradeCost => baseUpgradeCost;
    public override double UpgradeCostMultiplier => upgradeCostMultiplier;
}

using UnityEngine;

public abstract class SpiritStatConfig : UpgradeableConfig
{
    [Min(0)] public double baseUpgradeCost = 100d; // 첫 강화에 필요한 골드다.
    [Min(1)] public double upgradeCostMultiplier = 1.2d; // 레벨별 강화 비용 증가율이다.

    public override double BaseUpgradeCost => baseUpgradeCost;
    public override double UpgradeCostMultiplier => upgradeCostMultiplier;
}

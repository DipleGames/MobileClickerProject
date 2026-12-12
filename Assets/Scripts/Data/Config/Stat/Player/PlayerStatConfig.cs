using UnityEngine;

public abstract class PlayerStatConfig : UpgradeableConfig
{
    [Min(0)] public float baseUpgradeCost = 10f; // 첫 강화에 필요한 골드다.
    [Min(1)] public float upgradeCostMultiplier = 1.25f; // 레벨별 강화 비용 증가율이다.

    public override double BaseUpgradeCost => baseUpgradeCost;
    public override double UpgradeCostMultiplier => upgradeCostMultiplier;
}

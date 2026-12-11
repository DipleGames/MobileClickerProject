using UnityEngine;

public abstract class UpgradeableConfig : ScriptableObject
{
    [Min(0)]
    public float baseUpgradeCost = 10f;

    [Min(1)]
    public float upgradeCostMultiplier = 1.25f;
}
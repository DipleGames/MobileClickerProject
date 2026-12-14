using UnityEngine;
using System;

public class CriticalChanceManager : UpgradeableStat<CriticalChanceManager, CriticalChanceConfig>
{
    private double _artifactMultiplier = 0d;

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateCriticalChanceUpgradeUI;
    public override double CurrentValue => _config.baseChance + _config.chanceBonus * (Level - 1) + _artifactMultiplier;

    public void SetArtifactMultiplier(double multiplier)
    {
        _artifactMultiplier = multiplier;
        NotifyStatChanged();
    }

    public bool IsCritical()
    {
        if (CurrentValue <= 0d || (CurrentValue < 100d && UnityEngine.Random.value >= CurrentValue / 100d))
        {
            return false;
        }

        return true;
    }
}

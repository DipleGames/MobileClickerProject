using UnityEngine;
using System;

public class CriticalValueManager : UpgradeableStat<CriticalValueManager, CriticalValueConfig>
{
    private double _artifactMultiplier = 0;

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateCriticalValueUpgradeUI;
    public override double CurrentValue => _config.baseValue + _config.valueBonus * (Level - 1) + _artifactMultiplier;

    public void SetArtifactMultiplier(double multiplier)
    {
        _artifactMultiplier = multiplier;
        NotifyStatChanged();
    }
}

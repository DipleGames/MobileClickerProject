using UnityEngine;
using System;

public class CriticalValueManager : UpgradeableStat<CriticalValueManager, CriticalValueConfig>
{
    private double _artifactBonus = 0d;

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateCriticalValueUpgradeUI;
    public override double CurrentValue => _config.baseValue + _config.valueBonus * (Level - 1) + _artifactBonus;

    public void SetArtifactBonus(double bonus)
    {
        _artifactBonus = bonus;
        NotifyStatChanged();
    }
}

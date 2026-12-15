using System;

public class CriticalValueManager : CriticalStat<CriticalValueManager, CriticalValueConfig>
{
    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateCriticalValueUpgradeUI;
    protected override float BaseValue => _config.baseValue;
    protected override float IncreasePerLevel => _config.valueBonus;
}

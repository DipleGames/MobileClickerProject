using UnityEngine;
using System;

public class AbilityManager : UpgradeableStat<AbilityManager, AbilityConfig>
{
    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateAbilityLevelUpgradeUI;

    public override double CurrentValue => _config.baseAbility * Math.Pow(_config.abilityMultiplier, Level - 1);
}
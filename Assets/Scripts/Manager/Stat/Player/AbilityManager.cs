using System;

public class AbilityManager : UpgradeableStat<AbilityManager, AbilityConfig>
{
    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateAbilityLevelUpgradeUI;

    public override double CurrentValue => StatCalculator.CalculateExponentialValue(_config.baseAbility, _config.abilityMultiplier, Level);
}

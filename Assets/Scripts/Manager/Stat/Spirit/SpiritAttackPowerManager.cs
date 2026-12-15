using System;

public class SpiritAttackPowerManager : AttackStat<SpiritAttackPowerManager, SpiritAttackPowerConfig>
{
    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateSpiritAttackPowerLevelUpgradeUI;
    protected override double BaseAttack => _config.baseAttackPower;
    protected override double AttackMultiplier => _config.attackMultiplier;

    /// <summary>정령 공격력 축복 배율이 바뀌면 변경을 알린다.</summary>
    public void SetBuffMultiplier(float multiplier)
    {
        ApplyBuffMultiplier(multiplier);
    }
}

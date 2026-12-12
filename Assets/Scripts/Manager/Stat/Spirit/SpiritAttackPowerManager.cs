using System;

public class SpiritAttackPowerManager : UpgradeableStat<SpiritAttackPowerManager, SpiritAttackPowerConfig>
{
    private float _buffMultiplier = 1f; // 정령 공격력 축복 배율이다.
    private double _artifactMultiplier = 1d; // 유물의 정령 피해 합산 배율이다.

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateSpiritAttackPowerLevelUpgradeUI;
    public override double CurrentValue => _config.baseAttackPower * Math.Pow(_config.attackMultiplier, Level - 1)
        * _buffMultiplier * _artifactMultiplier;

    /// <summary>유물의 정령 피해 배율을 교체하고 변경을 알린다.</summary>
    public void SetArtifactMultiplier(double multiplier)
    {
        if (_artifactMultiplier == multiplier)
        {
            return;
        }

        _artifactMultiplier = multiplier;
        NotifyStatChanged();
    }

    /// <summary>정령 공격력 축복 배율을 교체하고 변경을 알린다.</summary>
    public void SetBuffMultiplier(float multiplier)
    {
        if (_buffMultiplier == multiplier)
        {
            return;
        }

        _buffMultiplier = multiplier;
        NotifyStatChanged();
    }
}

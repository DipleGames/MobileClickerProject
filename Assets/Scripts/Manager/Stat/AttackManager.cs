using UnityEngine;
using System;

public class AttackManager : UpgradeableStat<AttackManager, AttackConfig>
{
    private double _rebirthMultiplier = 1d;
    private double _buffMultiplier = 1d;
    private double _artifactMultiplier = 1d;

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateAttackLevelUpgradeUI;

    public override double CurrentValue => _config.baseAttack * Math.Pow(_config.attackMultiplier, Level - 1) * _rebirthMultiplier * _buffMultiplier * _artifactMultiplier;

    
    public void SetRebirthMultiplier(double multiplier)
    {
        _rebirthMultiplier = multiplier;
        NotifyStatChanged();
    }

    public void SetBuffMultiplier(double multiplier)
    {
        _buffMultiplier = multiplier;
        NotifyStatChanged();
    }

    public void SetArtifactMultiplier(double multiplier)
    {
        _artifactMultiplier = multiplier;
        NotifyStatChanged();
    }
}
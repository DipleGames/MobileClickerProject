using System;
using UnityEngine;

public class SpiritAttackIntervalManager : UpgradeableStat<SpiritAttackIntervalManager, SpiritAttackIntervalConfig>
{
    private float _speedMultiplier = 1f; // 정령 공격속도 축복 배율이다.

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateSpiritAttackIntervalLevelUpgradeUI;
    public override bool CanUpgrade => base.CanUpgrade && Level < _config.maxLevel;

    public override double CurrentValue
    {
        get
        {
            double interval = StatCalculator.CalculateExponentialValue(_config.baseInterval, _config.intervalMultiplier, Level);
            return Mathf.Max(_config.minimumInterval, (float)interval / _speedMultiplier);
        }
    }

    /// <summary>정령 공격속도 축복 배율을 교체하고 변경을 알린다.</summary>
    public void SetBuffMultiplier(float multiplier)
    {
        if (_speedMultiplier == multiplier)
        {
            return;
        }

        _speedMultiplier = multiplier;
        NotifyStatChanged();
    }
}

using UnityEngine;
using System;

public class DropManager : UpgradeableStat<DropManager, DropConfig>
{
    private double _pendingGold;

    private float _buffGoldMultiplier = 1f;
    private float _buffProbabilityMultiplier = 1f;
    private double _artifactGoldMultiplier = 1d;

    public double PendingGold => _pendingGold;

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateDropLevelUpgradeUI;

    public override double CurrentValue
    {
        get
        {
            float probability = StatCalculator.CalculateLinearValue(_config.baseProb, _config.dropProbBonus, Level, baseLevel: 0);
            return Math.Min(100d, probability * _buffProbabilityMultiplier);
        }
    }

    public event Action OnGoldDropped;

    public void SetArtifactGoldMultiplier(double multiplier)
    {
        _artifactGoldMultiplier = multiplier;
    }

    public void SetBuffMultipliers(float goldMultiplier, float probabilityMultiplier)
    {
        _buffGoldMultiplier = goldMultiplier;
        _buffProbabilityMultiplier = probabilityMultiplier;

        NotifyStatChanged();
    }

    public void DropGold(double damage)
    {
        if (damage <= 0 || double.IsNaN(damage) || double.IsInfinity(damage))
        {
            return;
        }

        if (UnityEngine.Random.value < CurrentValue / 100d)
        {
            _pendingGold += damage * _buffGoldMultiplier * _artifactGoldMultiplier;
            OnGoldDropped?.Invoke();
        }
    }

    public double CollectPendingGold()
    {
        double gold = _pendingGold;
        _pendingGold = 0;

        return gold;
    }
}

using UnityEngine;
using System;

public class SpiritCriticalChanceManager : UpgradeableStat<SpiritCriticalChanceManager, SpiritCriticalChanceConfig>
{
    private float _buffMultiplier = 1f; // 정령 치명타 확률 축복 배율이다.
    private double _artifactBonus = 0d; // 유물의 치명타 확률 추가  배율이다.

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateSpiritCriticalChanceLevelUpgradeUI;
    public override double CurrentValue => _config.baseChance +  _config.chanceBonus * (Level - 1) + _artifactBonus;

    /// <summary>유물의 정령 피해 배율을 교체하고 변경을 알린다.</summary>
    public void SetArtifactBonus(double bonus)
    {
        _artifactBonus = bonus;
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

    public bool IsCritical()
    {
        if (CurrentValue <= 0d || (CurrentValue < 100d && UnityEngine.Random.value >= CurrentValue / 100d))
        {
            return false;
        }

        return true;
    }
}

using UnityEngine;
using System;

public class SpiritCriticalValueManager : UpgradeableStat<SpiritCriticalValueManager, SpiritCriticalValueConfig>
{
    private float _buffMultiplier = 1f; // 정령 치명타 데미지 축복 배율이다.
    private double _artifactBonus = 0d; // 유물의 정령 피해 합산 배율이다.
    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateSpiritCriticalValueLevelUpgradeUI;
    public override double CurrentValue => _config.baseValue + _config.valueBonus * (Level - 1) + _artifactBonus;
    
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

}

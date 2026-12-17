using System;
using UnityEngine;

public class UpgradeManager : SingleTon<UpgradeManager>
{
    [Header("업그레이드 사운드 SFX")]
    [SerializeField] private AudioClip _upgradeFail;
    [SerializeField] private AudioClip _upgradeSuccess;

    /// <summary>강화 가능한 스탯만 비용을 차감하고 한 단계 올린다.</summary>
    public bool TryUpgradeStat(IUpgradeable stat)
    {
        if (stat == null || !stat.CanUpgrade)
        {
            return false;
        }

        return TryUpgrade(stat.UpgradeCost, stat.Upgrade, true);
    }

    /// <summary>골드 결제 후 스탯 또는 스킬을 강화하고 저장을 요청한다.</summary>
    public bool TryUpgrade(double cost, Action applyUpgrade, bool playSound = false)
    {
        if (applyUpgrade == null || cost < 0 || double.IsNaN(cost) || double.IsInfinity(cost))
        {
            return false;
        }

        if (!ScoreManager.Instance.TrySubtractGold(cost))
        {
            if (playSound)
            {
                AudioManager.Instance.PlaySoundEffect(_upgradeFail);
            }
            return false;
        }

        applyUpgrade();
        if (playSound)
        {
            AudioManager.Instance.PlaySoundEffect(_upgradeSuccess);
        }

        SaveDataChanges.Notify();
        return true;
    }
}

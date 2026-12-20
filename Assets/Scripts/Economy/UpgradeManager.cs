using BreakInfinity;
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

        return TryUpgrade(stat.UpgradeCost, stat.Upgrade);
    }

    /// <summary>결제 결과에 따라 효과음을 재생하고 강화에 성공하면 저장을 요청한다.</summary>
    public bool TryUpgrade(BigDouble cost, Action applyUpgrade)
    {
        if (applyUpgrade == null || cost < 0 || BigDouble.IsNaN(cost) || BigDouble.IsInfinity(cost))
        {
            return false;
        }

        if (!GoldManager.Instance.TrySubtractGold(cost))
        {
            AudioManager.Instance.PlaySoundEffect(_upgradeFail);
            return false;
        }

        applyUpgrade();
        AudioManager.Instance.PlaySoundEffect(_upgradeSuccess);
        SaveDataChanges.Notify();
        return true;
    }
}

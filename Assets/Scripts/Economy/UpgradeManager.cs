using BreakInfinity;
using System;
using UnityEngine;

public class UpgradeManager : SingleTon<UpgradeManager>
{
    [Header("업그레이드 사운드 SFX")]
    [SerializeField] private AudioClip _upgradeFail;
    [SerializeField] private AudioClip _upgradeSuccess;

    /// <summary>누른 시점의 잔액과 상한으로 단계를 다시 계산하고 총액을 한 번만 결제한다.</summary>
    public bool TryUpgradeStat(IUpgradeable stat, StatUpgradeMode mode)
    {
        if (stat == null || !stat.CanUpgrade)
        {
            return false;
        }

        var quote = stat.GetUpgradeQuote(mode, GoldManager.Instance.CurrentGold);
        if (quote.Levels == 0)
        {
            AudioManager.Instance.PlaySoundEffect(_upgradeFail);
            return false;
        }

        return TryUpgrade(quote.Cost, () => stat.Upgrade(quote.Levels));
    }

    /// <summary>잔액 부족일 때만 실패음을 재생하고 강화에 성공하면 저장을 요청한다.</summary>
    public bool TryUpgrade(BigDouble cost, Action applyUpgrade)
    {
        if (applyUpgrade == null)
        {
            return false;
        }

        if (!GoldManager.Instance.TrySubtractGold(cost, out bool insufficientGold))
        {
            if (insufficientGold)
            {
                AudioManager.Instance.PlaySoundEffect(_upgradeFail);
            }
            return false;
        }

        applyUpgrade();
        AudioManager.Instance.PlaySoundEffect(_upgradeSuccess);
        SaveDataChanges.Notify();
        return true;
    }
}

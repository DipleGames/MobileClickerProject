using UnityEngine;
using System;

public class UpgradeManager : SingleTon<UpgradeManager>
{
    [Header("업그레이드 사운드 SFX")]
    [SerializeField] private AudioClip _upgradeFail;
    [SerializeField] private AudioClip _upgradeSuccess;

    public double AttackPowerUpgradeCost => AttackManager.Instance.UpgradeCost;
    public double AbilityPowerUpgradeCost => AbilityManager.Instance.UpgradeCost;
    public double DropProbUpgradeCost => DropManager.Instance.UpgradeCost;

    public void HandleAttackUpgradeButtonClicked()
    {
        TryUpgradeStat(AttackManager.Instance);
    }

    public void HandleAbilityUpgradeButtonClicked()
    {
        TryUpgradeStat(AbilityManager.Instance);
    }

    public void HandleDropUpgradeButtonClicked()
    {
        TryUpgradeStat(DropManager.Instance);
    }

    public bool TryUpgradeStat<T, TConfig>(UpgradeableStat<T, TConfig> stat)
        where T : MonoBehaviour
        where TConfig : UpgradeableConfig
    {
        if (stat == null)
        {
            return false;
        }

        return TryUpgrade(stat.UpgradeCost, stat.Upgrade, true);
    }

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
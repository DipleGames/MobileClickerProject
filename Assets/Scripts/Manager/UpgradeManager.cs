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
    public double CriticalChanceUpgradeCost => CriticalChanceManager.Instance.UpgradeCost;
    public double CriticalValueUpgradeCost => CriticalValueManager.Instance.UpgradeCost;

#region 플레이어 스탯 강화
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

    public void HandleCriticalChanceUpgradeButtonClicked()
    {
        TryUpgradeStat(CriticalChanceManager.Instance);
    }

    public void HandleCriticalValueUpgradeButtonClicked()
    {
        TryUpgradeStat(CriticalValueManager.Instance);
    }
#endregion

#region  정령 스탯 강화
    /// <summary>정령 공격력 강화 버튼의 요청을 공통 강화 처리로 전달한다.</summary>
    public void HandleSpiritAttackPowerUpgradeButtonClicked()
    {
        TryUpgradeStat(SpiritAttackPowerManager.Instance);
    }

    /// <summary>정령 공격 간격 강화 버튼의 요청을 공통 강화 처리로 전달한다.</summary>
    public void HandleSpiritAttackIntervalUpgradeButtonClicked()
    {
        TryUpgradeStat(SpiritAttackIntervalManager.Instance);
    }

    /// <summary>정령 치명타 확률 강화 버튼의 요청을 공통 강화 처리로 전달한다.</summary>
    public void HandleSpiritCriticalChanceUpgradeButtonClicked()
    {
        TryUpgradeStat(SpiritCriticalChanceManager.Instance);
    }

    /// <summary>정령 공격 간격 강화 버튼의 요청을 공통 강화 처리로 전달한다.</summary>
    public void HandleSpiritCriticalValueUpgradeButtonClicked()
    {
        TryUpgradeStat(SpiritCriticalValueManager.Instance);
    }
#endregion

    /// <summary>비용을 차감하기 전에 대상과 강화 가능 여부를 확인한다.</summary>
    public bool TryUpgradeStat<T, TConfig>(UpgradeableStat<T, TConfig> stat)
        where T : MonoBehaviour
        where TConfig : UpgradeableConfig
    {
        if (stat == null || !stat.CanUpgrade)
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

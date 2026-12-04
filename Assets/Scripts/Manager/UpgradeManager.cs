using UnityEngine;
using UnityEngine.Serialization;
using System;
public class UpgradeManager : SingleTon<UpgradeManager>
{
    [Header("업그레이드 사운드 SFX")]
    [SerializeField] private AudioClip _upgradeFail;
    [SerializeField] private AudioClip _upgradeSuccess;

    public double AttackPowerUpgradeCost
    {
        get
        {
            AttackConfig config = AttackManager.Instance.AttackConfig;
            double cost = config.baseUpgradeCost *  Math.Pow(config.upgradeCostMultiplier, AttackManager.Instance.AttackLevel - 1);
            return Math.Ceiling(cost);
        }
    }

    public double AbilityPowerUpgradeCost
    {
        get
        {
            AbilityConfig config = AbilityManager.Instance.AbilityConfig;
            double cost = config.baseUpgradeCost *  Math.Pow(config.upgradeCostMultiplier, AbilityManager.Instance.AbilityLevel - 1);
            return Math.Ceiling(cost);
        }
    }

    public double DropProbUpgradeCost
    {
        get
        {
            DropConfig config = DropManager.Instance.DropConfig;
            double cost = config.baseUpgradeCost *  Math.Pow(config.upgradeCostMultiplier, DropManager.Instance.DropLevel - 1);
            return Math.Ceiling(cost);
        }
    }

    /// <summary>
    /// 골드를 지불해 공격력 레벨을 올리고 결과 사운드를 재생한다.
    /// </summary>
    public void HandleAttackUpgradeButtonClicked()
    {
        TryUpgrade(AttackPowerUpgradeCost, AttackManager.Instance.UpgradeAttack, true);
    }

    /// <summary>
    /// 골드를 지불해 능력 레벨을 올리고 결과 사운드를 재생한다.
    /// </summary>
    public void HandleAbilityUpgradeButtonClicked()
    {
        TryUpgrade(AbilityPowerUpgradeCost, AbilityManager.Instance.UpgradeAbility, true);
    }

    /// <summary>
    /// 골드를 지불해 드롭 레벨을 올리고 결과 사운드를 재생한다.
    /// </summary>
    public void HandleDropUpgradeButtonClicked()
    {
        TryUpgrade(DropProbUpgradeCost, DropManager.Instance.UpgradeDropProbability, true);
    }

    /// <summary>
    /// 비용 차감과 강화 적용이 모두 끝난 경우에만 공통 저장 변경을 알린다.
    /// </summary>
    public bool TryUpgrade(double cost, Action applyUpgrade, bool playSound = false)
    {
        if (!ScoreManager.Instance.TrySubtractGold(cost))
        {
            if (playSound)
            {
                AudioManager.Instance.PlaySoundEffect(_upgradeFail);
            }
            return false;
        }
        if (playSound)
        {
            AudioManager.Instance.PlaySoundEffect(_upgradeSuccess);
        }
        applyUpgrade();
        SaveDataChanges.Notify();
        return true;
    }
}


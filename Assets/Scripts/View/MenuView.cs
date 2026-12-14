using UnityEngine;

public class MenuView : MonoBehaviour
{
    [SerializeField] private ActionRowUI _attackRow; // 플레이어 공격력 강화 표시다.
    [SerializeField] private ActionRowUI _abilityRow; // 플레이어 주문력 강화 표시다.
    [SerializeField] private ActionRowUI _dropRow; // 골드 드롭 확률 강화 표시다.
    [SerializeField] private ActionRowUI _criticalChanceRow; // 치명타 확률 강화 표시다.
    [SerializeField] private ActionRowUI _criticalValueRow; // 치명타 밸류 강화 표시다.
    [SerializeField] private ActionRowUI _spiritPowerRow; // 정령 공격력 강화 표시다.
    [SerializeField] private ActionRowUI _spiritIntervalRow; // 정령 공격 간격 강화 표시다.
    [SerializeField] private ActionRowUI _spiritCriticalChanceRow; // 정령 치명타 확률 강화 표시다.
    [SerializeField] private ActionRowUI _spiritCriticalValueRow; // 정령 치명타 밸류 강화 표시다.

    /// <summary>
    /// 개인정보 처리방침 페이지를 연다.
    /// </summary>
    /// <summary>
    /// 스킬 전용 View에 목록 생성을 요청한다.
    /// </summary>
    public void CreateSkillButtons()
    {
        ViewContainer.Instance.skillView.CreateSkillButtons();
    }

    public void OpenPrivacyPolicy()
    {
        PrivacyPolicyService.Open();
    }

#region 플레이어
    /// <summary>
    /// 공격력 강화 행에 레벨과 현재 수치 및 비용을 표시한다.
    /// </summary>
    public void UpdateAttackLevelUpgradeUI()
    {
        _attackRow.SetHeader("공격력 강화", AttackManager.Instance.Level);
        _attackRow.SetDetail($"현재 공격력 {NumberFormatter.Format(AttackManager.Instance.CurrentValue)}");
        _attackRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.AttackPowerUpgradeCost), true);
    }

    /// <summary>
    /// 주문력 강화 행에 레벨과 현재 수치 및 비용을 표시한다.
    /// </summary>
    public void UpdateAbilityLevelUpgradeUI()
    {
        _abilityRow.SetHeader("주문력 강화", AbilityManager.Instance.Level);
        _abilityRow.SetDetail($"현재 주문력 {NumberFormatter.Format(AbilityManager.Instance.CurrentValue)}");
        _abilityRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.AbilityPowerUpgradeCost), true);
    }

    /// <summary>
    /// 드롭 강화 행에 레벨과 현재 확률 및 비용을 표시한다.
    /// </summary>
    public void UpdateDropLevelUpgradeUI()
    {
        _dropRow.SetHeader("드롭 확률 강화", DropManager.Instance.Level);
        _dropRow.SetDetail($"현재 확률 {NumberFormatter.FormatPercent(DropManager.Instance.CurrentValue)}");
        _dropRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.DropProbUpgradeCost), true);
    }

    /// <summary>
    /// 크리티컬 확률 행에 레벨과 현재 확률 및 비용을 표시한다.
    /// </summary>
    public void UpdateCriticalChanceUpgradeUI()
    {
        _criticalChanceRow.SetHeader("치명타 확률 강화", CriticalChanceManager.Instance.Level);
        _criticalChanceRow.SetDetail($"현재 확률 {NumberFormatter.FormatPercent(CriticalChanceManager.Instance.CurrentValue)}");
        _criticalChanceRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.CriticalChanceUpgradeCost), true);
    }

    /// <summary>
    /// 크리티컬 밸류 행에 레벨과 현재 수치 및 비용을 표시한다.
    /// </summary>
    public void UpdateCriticalValueUpgradeUI()
    {
        _criticalValueRow.SetHeader("치명타 데미지 강화", CriticalValueManager.Instance.Level);
        _criticalValueRow.SetDetail($"현재 수치 {NumberFormatter.Format(CriticalValueManager.Instance.CurrentValue)}배");
        _criticalValueRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.CriticalValueUpgradeCost), true);
    }
#endregion


#region 정령
    /// <summary>
    /// 정령 공격력 행에 레벨과 현재 수치 및 비용을 표시한다.
    /// </summary>
    public void UpdateSpiritAttackPowerLevelUpgradeUI()
    {
        SpiritAttackPowerManager power = SpiritAttackPowerManager.Instance;
        _spiritPowerRow.SetHeader("정령 공격력 강화", power.Level);
        _spiritPowerRow.SetDetail($"현재 공격력 {NumberFormatter.Format(power.CurrentValue)}");
        _spiritPowerRow.SetAction("강화", NumberFormatter.Format(power.UpgradeCost), power.CanUpgrade);
    }

    /// <summary>
    /// 정령 공격 간격 행에 수치와 비용 또는 최대 상태를 표시한다.
    /// </summary>
    public void UpdateSpiritAttackIntervalLevelUpgradeUI()
    {
        SpiritAttackIntervalManager interval = SpiritAttackIntervalManager.Instance;
        _spiritIntervalRow.SetHeader("정령 공격 간격 강화", interval.Level);
        _spiritIntervalRow.SetDetail($"현재 간격 {(float)interval.CurrentValue:F1}초");
        bool isMax = !interval.CanUpgrade;
        _spiritIntervalRow.SetAction(isMax ? "MAX" : "강화", isMax ? "—" : NumberFormatter.Format(interval.UpgradeCost), !isMax);
    }

    /// <summary>
    /// 정령 치명타 확률 간격 행에 확률과 비용 또는 최대 상태를 표시한다.
    /// </summary>
    public void UpdateSpiritCriticalChanceLevelUpgradeUI()
    {
        SpiritCriticalChanceManager chance = SpiritCriticalChanceManager.Instance;
        _spiritCriticalChanceRow.SetHeader("정령 치명타 확률 강화", chance.Level);
        _spiritCriticalChanceRow.SetDetail($"현재 확률 {NumberFormatter.FormatPercent(chance.CurrentValue)}");
        bool isMax = !chance.CanUpgrade;
        _spiritCriticalChanceRow.SetAction(isMax ? "MAX" : "강화", isMax ? "—" : NumberFormatter.Format(chance.UpgradeCost), !isMax);
    }

    /// <summary>
    /// 정령 공격 간격 행에 수치와 비용 또는 최대 상태를 표시한다.
    /// </summary>
    public void UpdateSpiritCriticalValueLevelUpgradeUI()
    {
        SpiritCriticalValueManager value = SpiritCriticalValueManager.Instance;
        _spiritCriticalValueRow.SetHeader("정령 치명타 데미지 강화", value.Level);
        _spiritCriticalValueRow.SetDetail($"현재 수치 {(float)value.CurrentValue:F1}초");
        _spiritCriticalValueRow.SetAction("강화", NumberFormatter.Format(value.UpgradeCost), true);
    }
#endregion
}

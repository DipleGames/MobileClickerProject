using UnityEngine;

public class MenuView : MonoBehaviour
{
    [SerializeField] private ActionRowUI _attackRow; // 플레이어 공격력 강화 표시다.
    [SerializeField] private ActionRowUI _abilityRow; // 플레이어 주문력 강화 표시다.
    [SerializeField] private ActionRowUI _dropRow; // 골드 드롭 확률 강화 표시다.
    [SerializeField] private ActionRowUI _spiritPowerRow; // 정령 공격력 강화 표시다.
    [SerializeField] private ActionRowUI _spiritIntervalRow; // 정령 공격 간격 강화 표시다.

    /// <summary>
    /// 개인정보 처리방침 페이지를 연다.
    /// </summary>
    public void OpenPrivacyPolicy()
    {
        PrivacyPolicyService.Open();
    }

    /// <summary>
    /// 공격력 강화 행에 레벨과 현재 수치 및 비용을 표시한다.
    /// </summary>
    public void UpdateAttackLevelUpgradeUI()
    {
        _attackRow.SetHeader("공격력 강화", AttackManager.Instance.AttackLevel);
        _attackRow.SetDetail($"현재 공격력 {NumberFormatter.Format(AttackManager.Instance.CurrentAttackPower)}");
        _attackRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.AttackPowerUpgradeCost), true);
    }

    /// <summary>
    /// 주문력 강화 행에 레벨과 현재 수치 및 비용을 표시한다.
    /// </summary>
    public void UpdateAbilityLevelUpgradeUI()
    {
        _abilityRow.SetHeader("주문력 강화", AbilityManager.Instance.AbilityLevel);
        _abilityRow.SetDetail($"현재 주문력 {NumberFormatter.Format(AbilityManager.Instance.CurrentAbilityPower)}");
        _abilityRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.AbilityPowerUpgradeCost), true);
    }

    /// <summary>
    /// 드롭 강화 행에 레벨과 현재 확률 및 비용을 표시한다.
    /// </summary>
    public void UpdateDropLevelUpgradeUI()
    {
        _dropRow.SetHeader("드롭 확률 강화", DropManager.Instance.DropLevel);
        _dropRow.SetDetail($"현재 확률 {NumberFormatter.FormatPercent(DropManager.Instance.CurrentDropProb)}");
        _dropRow.SetAction("강화", NumberFormatter.Format(UpgradeManager.Instance.DropProbUpgradeCost), true);
    }

    /// <summary>
    /// 스킬 전용 View에 목록 생성을 요청한다.
    /// </summary>
    public void CreateSkillButtons()
    {
        ViewContainer.Instance.skillView.CreateSkillButtons();
    }

    /// <summary>
    /// 정령 공격력 행에 레벨과 현재 수치 및 비용을 표시한다.
    /// </summary>
    public void UpdateSpiritAttackPowerLevelUpgradeUI()
    {
        _spiritPowerRow.SetHeader("정령 공격력 강화", SpiritManager.Instance.SpiritAttackPowerLevel);
        _spiritPowerRow.SetDetail($"현재 공격력 {NumberFormatter.Format(SpiritManager.Instance.CurrentSpiritAttackPower)}");
        _spiritPowerRow.SetAction("강화", NumberFormatter.Format(SpiritManager.Instance.SpiritAttackPowerUpgradeCost), true);
    }

    /// <summary>
    /// 정령 공격 간격 행에 수치와 비용 또는 최대 상태를 표시한다.
    /// </summary>
    public void UpdateSpiritAttackIntervalLevelUpgradeUI()
    {
        _spiritIntervalRow.SetHeader("정령 공격 간격 강화", SpiritManager.Instance.SpiritAttackIntervalLevel);
        _spiritIntervalRow.SetDetail($"현재 간격 {SpiritManager.Instance.CurrentSpiritAttackInterval:F1}초");
        bool isMax = SpiritManager.Instance.IsSpiritAttackIntervalMax;
        _spiritIntervalRow.SetAction(isMax ? "MAX" : "강화", isMax ? "—" : NumberFormatter.Format(SpiritManager.Instance.SpiritAttackIntervalUpgradeCost), !isMax);
    }

}

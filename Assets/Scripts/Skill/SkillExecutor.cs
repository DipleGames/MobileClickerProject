using UnityEngine;

public class SkillExecutor : MonoBehaviour
{
    [SerializeField] private SkillRuntime _skill; // 슬롯에 장착된 스킬이다.
    public static event System.Action OnEquipmentChanged; // 슬롯 장착 변경을 알린다.
    public event System.Action OnSkillChanged; // 이 슬롯의 스킬 변경을 알린다.
    public SkillRuntime Skill => _skill;

    /// <summary>
    /// 슬롯의 스킬을 지정하고 변경을 알린다.
    /// </summary>
    public void SetSkill(SkillRuntime skill)
    {
        _skill = skill;
        OnSkillChanged?.Invoke();
        OnEquipmentChanged?.Invoke();
    }

    /// <summary>
    /// 슬롯의 스킬을 해제하고 저장 변경을 알린다.
    /// </summary>
    public void UnequipSkill()
    {
        if (_skill == null || _skill.RemainingCoolTime > 0f)
        {
            return;
        }

        SetSkill(null);
        SaveDataChanges.Notify();
    }

    /// <summary>
    /// 슬롯 클릭 시 관리 모드에 따라 스킬을 사용하거나 장착을 해제한다.
    /// </summary>
    public void HandleSkillSlotClicked()
    {
        if (_skill == null || _skill.Config == null)
        {
            return;
        }

        if (!SkillManagement.Instance.IsSkillManagementMode) // 스킬 관리 모드가 아니면
        {
            SkillManager.Instance.UseSkill(_skill.Config.skillID);
        }
        else // 스킬 관리 모드면
        {
            UnequipSkill();
        }
    }
}

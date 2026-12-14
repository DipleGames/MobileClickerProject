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
    /// 재사용 대기 중이 아닌 습득 스킬을 해제하고 저장 변경을 알린다.
    /// </summary>
    public void UnequipSkill()
    {
        if (_skill == null || _skill.Config == null || _skill.RemainingCoolTime > 0f)
        {
            return;
        }

        SetSkill(null);
        SaveDataChanges.Notify();
    }

    /// <summary>
    /// 장착할 스킬을 선택했다면 배치하고, 평소에는 장착된 스킬을 사용한다.
    /// </summary>
    public void HandleSkillSlotClicked()
    {
        SkillManagement management = SkillManagement.Instance;
        if (management.HasSelectedSkill)
        {
            management.TryEquipSelectedSkill(this);
            return;
        }
        if (_skill == null || _skill.Config == null)
        {
            return;
        }

        SkillManager.Instance.UseSkill(_skill.Config.skillID);
    }
}

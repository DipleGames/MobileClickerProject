using UnityEngine;

public class SkillExecutor : MonoBehaviour
{
    [SerializeField] private SkillRuntime _skill; // 슬롯에 장착된 스킬이다.
    public SkillRuntime Skill => _skill;

    /// <summary>슬롯에 스킬을 장착하거나 비운다. 전체 장착 변경은 SkillLoadout에서 한 번 알린다.</summary>
    internal void SetSkill(SkillRuntime skill)
    {
        _skill = skill;
    }

    /// <summary>길게 누른 슬롯의 장착 해제를 요청한다.</summary>
    public void UnequipSkill()
    {
        SkillLoadout.Instance.UnequipSkill(this);
    }

    /// <summary>
    /// 장착할 스킬을 선택했다면 배치하고, 평소에는 장착된 스킬을 사용한다.
    /// </summary>
    public void HandleSkillSlotClicked()
    {
        SkillLoadout loadout = SkillLoadout.Instance;
        if (loadout.HasSelectedSkill)
        {
            loadout.TryEquipSelectedSkill(this);
            return;
        }
        if (_skill == null || _skill.Config == null)
        {
            return;
        }

        SkillManager.Instance.UseSkill(_skill.Config.skillID);
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>스킬 선택과 슬롯 장착을 관리하고 저장된 순서대로 장착 상태를 복원한다.</summary>
public class SkillLoadout : SingleTon<SkillLoadout>
{
    [SerializeField] private List<SkillExecutor> _skillExecutors = new(); // 저장 순서에 맞춘 장착 슬롯이다.
    public List<SkillExecutor> SkillExecutors => _skillExecutors;
    public SkillRuntime SelectedSkill { get; private set; }
    public bool HasSelectedSkill => SelectedSkill != null;
    public string SelectionMessage { get; private set; }
    public event System.Action OnEquipmentChanged; // 모든 슬롯에 장착 변경이나 복원을 반영한 후 한 번 알린다.
    public event System.Action OnSelectionChanged; // 장착 선택과 안내 변경을 알린다.

    /// <summary>
    /// 습득한 스킬을 장착 대상으로 선택하고 같은 스킬을 다시 고르면 취소한다.
    /// </summary>
    public void SelectSkill(int skillId)
    {
        SkillRuntime skill = SkillManager.Instance.GetSkill(skillId);
        if (skill == null || skill.Config == null || !skill.Data.isUnlocked)
        {
            return;
        }
        if (SelectedSkill == skill)
        {
            CancelSelection();
            return;
        }
        SelectedSkill = skill;
        SelectionMessage = skill.Config.skillName + " · 장착할 슬롯을 선택하세요";
        OnSelectionChanged?.Invoke();
    }

    /// <summary>
    /// 재사용 대기 중인 스킬을 제외하고 이동할 슬롯과 대상 슬롯이 모두 확정되면 한 번 알린다.
    /// </summary>
    public bool TryEquipSelectedSkill(SkillExecutor target)
    {
        if (SelectedSkill == null || target == null || !_skillExecutors.Contains(target))
        {
            return false;
        }
        SkillRuntime skill = SelectedSkill;
        SkillRuntime previous = target.Skill;
        if (skill.RemainingCoolTime > 0f || (previous != null && previous.Config != null && previous.RemainingCoolTime > 0f))
        {
            SelectionMessage = "재사용 대기 중인 스킬은 이동하거나 교체할 수 없습니다";
            OnSelectionChanged?.Invoke();
            return false;
        }
        if (previous == skill)
        {
            CancelSelection();
            return true;
        }
        foreach (SkillExecutor executor in _skillExecutors)
        {
            if (executor != null && executor != target && executor.Skill?.Config?.skillID == skill.Config.skillID)
            {
                executor.SetSkill(null);
            }
        }
        target.SetSkill(skill);
        OnEquipmentChanged?.Invoke();
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillEquip);
        CancelSelection();
        SaveDataChanges.Notify();
        return true;
    }

    /// <summary>사용 가능한 슬롯의 스킬을 해제하고 장착 표시와 저장을 갱신한다.</summary>
    internal void UnequipSkill(SkillExecutor slot)
    {
        if (slot.Skill?.Config == null || slot.Skill.RemainingCoolTime > 0f)
        {
            return;
        }
        slot.SetSkill(null);
        OnEquipmentChanged?.Invoke();
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillUnequip);
        SaveDataChanges.Notify();
    }

    /// <summary>
    /// 장착 대상 선택을 취소한다.
    /// </summary>
    public void CancelSelection()
    {
        if (SelectedSkill == null)
        {
            return;
        }
        SelectedSkill = null;
        SelectionMessage = null;
        OnSelectionChanged?.Invoke();
    }

    /// <summary>전투력과 광맥 체력 계산에 사용할 습득한 스킬을 슬롯 순서대로 복사한다.</summary>
    public void CopyEquippedSkillsTo(List<SkillRuntime> destination)
    {
        destination.Clear();
        foreach (SkillExecutor slot in _skillExecutors)
        {
            SkillRuntime skill = slot != null ? slot.Skill : null;
            if (skill?.Config != null && skill.Config.skillEffect != null && skill.Data.isUnlocked)
            {
                destination.Add(skill);
            }
        }
    }

    /// <summary>지정한 스킬의 장착 위치를 찾고 미장착 상태이면 -1을 반환한다.</summary>
    public int GetEquippedSlotIndex(int skillId)
    {
        for (int i = 0; i < _skillExecutors.Count; i++)
        {
            SkillExecutor executor = _skillExecutors[i];
            if (executor != null && executor.Skill?.Config?.skillID == skillId)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// 장착한 스킬의 ID를 반환하고 스킬이나 설정이 없는 슬롯은 -1로 기록한다.
    /// </summary>
    public int[] GetEquippedSkillIds()
    {
        int[] equippedIDs = new int[_skillExecutors.Count];

        for (int i = 0; i < _skillExecutors.Count; i++)
        {
            SkillExecutor executor = _skillExecutors[i];

            if (executor == null || executor.Skill == null || executor.Skill.Config == null)
            {
                equippedIDs[i] = -1;
                continue;
            }

            equippedIDs[i] = executor.Skill.Config.skillID;
        }

        return equippedIDs;
    }

    /// <summary>
    /// 이전 ID를 변환하고 등록된 습득 스킬만 중복 없이 복원한 후 한 번 알린다.
    /// </summary>
    public void RestoreEquippedSkills(int[] equippedIDs)
    {
        CancelSelection();
        HashSet<int> restored = new();
        for (int i = 0; i < _skillExecutors.Count; i++)
        {
            SkillExecutor executor = _skillExecutors[i];
            if (executor == null)
            {
                continue;
            }
            int savedId = equippedIDs != null && i < equippedIDs.Length ? equippedIDs[i] : -1;
            int skillId = SkillSaveMapper.ResolveSavedSkillId(savedId);
            SkillRuntime skill = skillId >= 0 ? SkillManager.Instance.GetSkill(skillId) : null;
            bool canEquip = skill != null && skill.Config != null && skill.Data.isUnlocked && restored.Add(skillId);
            executor.SetSkill(canEquip ? skill : null);
        }
        OnEquipmentChanged?.Invoke();
    }
}

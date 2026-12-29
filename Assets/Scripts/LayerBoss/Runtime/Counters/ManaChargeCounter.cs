/// <summary>장착창과 마력 응축 판정이 같은 사용 가능 조건을 읽도록 한다.</summary>
internal static class ManaChargeCounter
{
    /// <summary>실제로 장착되어 있고 사용 준비가 끝난 스킬인지 검사한다.</summary>
    internal static bool IsReady(SkillExecutor slot)
    {
        return slot != null && slot.isActiveAndEnabled && slot.Skill?.Config != null
            && slot.Skill.Config.skillEffect != null && slot.Skill.CanUse();
    }

    /// <summary>장착 선택 중에는 슬롯을 눌러도 시전되지 않으므로 추첨에서 제외한다.</summary>
    internal static bool HasReadySlot()
    {
        SkillLoadout loadout = SkillLoadout.Instance;
        if (loadout.HasSelectedSkill)
        {
            return false;
        }
        foreach (SkillExecutor slot in loadout.SkillExecutors)
        {
            if (IsReady(slot))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>사용이 성립한 스킬을 현재 장착 목록에서 확인한다. 이미 시작된 쿨타임은 무시한다.</summary>
    internal static bool IsEquipped(SkillConfig config)
    {
        return config != null && SkillLoadout.Instance.GetEquippedSlotIndex(config.skillID) >= 0;
    }
}

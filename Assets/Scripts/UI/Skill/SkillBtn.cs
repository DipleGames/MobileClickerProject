using UnityEngine;

public class SkillBtn : MonoBehaviour
{
    private SkillRuntime _skill; // 구매 요청 대상 스킬이다.
    public event System.Action OnSkillChanged; // 연결된 스킬 변경을 알린다.
    public SkillRuntime Skill => _skill;

    /// <summary>
    /// 구매 요청 대상 스킬을 연결하고 변경을 알린다.
    /// </summary>
    public void SetSkill(SkillRuntime skill)
    {
        _skill = skill;
        OnSkillChanged?.Invoke();
    }

    /// <summary>
    /// 미습득 스킬의 골드 구매를 요청한다.
    /// </summary>
    public void HandleSkillButtonClicked()
    {
        if (_skill != null && !_skill.Data.isUnlocked)
        {
            SkillManager.Instance.TryPurchaseSkill(_skill.Config.skillID);
        }
        else if(_skill != null && _skill.Data.isUnlocked)
        {
            SkillManager.Instance.TryUpgradeSkill(_skill.Config.skillID);
        }
    }
}

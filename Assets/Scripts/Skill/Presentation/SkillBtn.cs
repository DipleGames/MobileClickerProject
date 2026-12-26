using UnityEngine;

public class SkillBtn : MonoBehaviour
{
    public SkillRuntime Skill { get; private set; }

    /// <summary>
    /// 구매와 강화 요청을 보낼 스킬을 지정한다.
    /// </summary>
    public void SetSkill(SkillRuntime skill)
    {
        Skill = skill;
    }

    /// <summary>보유 스킬은 강화를, 미습득 스킬은 구매를 요청한다.</summary>
    public void HandleSkillButtonClicked()
    {
        if (Skill == null)
        {
            return;
        }

        if (Skill.Data.isUnlocked)
        {
            SkillManager.Instance.TryUpgradeSkill(Skill.Config.skillID);
        }
        else
        {
            SkillManager.Instance.TryPurchaseSkill(Skill.Config.skillID);
        }
    }
}

using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/CriticalHit")]
public class CriticalHit : SkillEffect
{
    /// <summary>
    /// 주문력을 기준으로 계산한 치명타 스킬 피해를 현재 몬스터에게 적용한다.
    /// </summary>
    public override void Execute(SkillRuntime skill)
    {
        double damage = skill.Config.skillMultiplier * AbilityManager.Instance.CurrentAbilityPower;
        Debug.Log($"{damage}");
        StageManager.Instance.CurrentMonster.ApplyDamage(true, damage);
    }
}

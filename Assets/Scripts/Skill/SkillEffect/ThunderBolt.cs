using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/ThunderBolt")]
public class ThunderBolt : SkillEffect
{
    /// <summary>
    /// 주문력과 유물 스킬 피해 배율을 반영한 번개 피해를 몬스터에게 적용한다.
    /// </summary>
    public override void Execute(SkillRuntime skill)
    {
        double damage = skill.Config.skillMultiplier * AbilityManager.Instance.CurrentAbilityPower * (1d + ArtifactManager.Instance.EffectSummary.SkillDamageBonus);
        Debug.Log($"{damage}");
        StageManager.Instance.CurrentMonster.ApplyDamage(true, damage);
    }
}

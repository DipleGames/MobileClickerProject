using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/ThunderBolt")]
public class ThunderBolt : SkillEffect
{
    /// <summary>
    /// 적중 소리와 주문력 및 유물 배율을 반영한 번개 피해를 적용한다.
    /// </summary>
    public override void Execute(SkillRuntime skill)
    {
        double damage = 
        skill.Config.skillMultiplier * 
        AbilityManager.Instance.CurrentValue * 
        skill.Data.skillLevel *
        (1d + ArtifactManager.Instance.EffectSummary.SkillDamageBonus);
        
        Debug.Log($"{damage}");
        HapticManager.Instance?.Vibrate(15, 100);
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillImpact);
        StageManager.Instance.CurrentMonster.ApplyDamage(damage, DamageType.Skill);
    }
}

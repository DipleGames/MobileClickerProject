using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/RageBurst")]
public sealed class RageBurst : SkillEffect
{
    /// <summary>분노를 소모하지 않고 현재 분노 배율을 반영한 피해를 준다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        double damage = CalculateHitDamage(skill) * RageClickManager.Instance.RageGaugeMultiplier;
        StageManager.Instance.CurrentMonster.ApplyDamage(damage, DamageType.Skill);
    }
}

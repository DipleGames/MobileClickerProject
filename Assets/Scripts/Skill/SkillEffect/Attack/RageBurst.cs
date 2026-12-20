using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/RageBurst")]
public sealed class RageBurst : SkillEffect
{
    /// <summary>폭발 진동을 재생하고 분노를 소모하지 않은 채 현재 분노 배율을 반영한 피해를 준다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        BigDouble damage = CalculateHitDamage(skill) * RageClickManager.Instance.RageGaugeMultiplier;
        HapticManager.Instance?.Vibrate(42, 165);
        StageManager.Instance.CurrentMonster.ApplyDamage(damage, DamageType.Skill);
    }
}

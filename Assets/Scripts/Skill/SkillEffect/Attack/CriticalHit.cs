using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/CriticalHit")]
public class CriticalHit : SkillEffect
{
    /// <summary>적중 시점에 공통 계산으로 급소 강타의 용사 스킬 피해를 구하고 적중 진동과 효과음을 재생한 뒤 몬스터에게 적용한다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        BigDouble damage = CalculateHitDamage(skill);

        HapticManager.Instance?.Vibrate(15, 75);
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillImpact);
        StageManager.Instance.CurrentMonster.ApplyDamage(DamageRequest.CreateSkill(damage));
    }
}

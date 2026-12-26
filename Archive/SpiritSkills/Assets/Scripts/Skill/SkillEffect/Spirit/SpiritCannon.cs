using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritCannon")]
public sealed class SpiritCannon : SpiritSkillEffect
{
    /// <summary>정령포가 도착하면 적중음을 재생하고 정령 스킬 직격을 한 번 전달한다.</summary>
    protected override void Attack(BigDouble damage)
    {
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillImpact);
        StageManager.Instance.CurrentMonster.ApplyDamage(DamageRequest.CreateSkill(damage, DamageSource.SpiritSkill));
    }
}

using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritCannon")]
public sealed class SpiritCannon : SpiritSkillEffect
{
    /// <summary>정령포가 도착하면 적중음을 재생하고 정령 스킬 피해를 한 번 적용한다.</summary>
    protected override void Attack(BigDouble damage)
    {
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillImpact);
        StageManager.Instance.CurrentMonster.ApplyDamage(damage, DamageType.Skill, source: DamageSource.SpiritSkill);
    }
}

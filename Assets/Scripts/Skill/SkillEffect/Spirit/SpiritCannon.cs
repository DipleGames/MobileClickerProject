using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Spirit/SpiritCannon")]
public sealed class SpiritCannon : SpiritSkillEffect
{
    /// <summary>정령포가 도착하면 적중음을 재생하며 한 번에 피해를 준다.</summary>
    protected override void Attack(double damage)
    {
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillImpact);
        StageManager.Instance.CurrentMonster.ApplyDamage(damage, DamageType.Skill);
    }
}

using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/BladeRain")]
public sealed class BladeRain : SkillEffect
{
    [SerializeField, Min(1)] private int _hitCount = 5; // 한 번의 시전으로 가하는 타격 수다.
    [SerializeField, Min(0.01f)] private float _hitInterval = 0.2f; // 연속 타격 사이의 게임 시간(초)이다.

    public int HitCount => _hitCount;
    public float HitInterval => _hitInterval;

    /// <summary>시전 시 한 타의 용사 스킬 피해와 후속 타격음을 정하고 연속 공격을 시작한다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        BigDouble damage = CalculateHitDamage(skill);
        AudioClip hitSound = skill.Config.skill_SFX;
        SkillManager.Instance.StartRepeatedAttack(_hitCount, _hitInterval, index =>
        {
            if (index > 0)
            {
                AudioManager.Instance?.PlaySoundEffect(hitSound);
            }
            HapticManager.Instance?.Vibrate(12, 70);
            StageManager.Instance.CurrentMonster.ApplyDamage(DamageRequest.CreateSkill(damage));
        });
    }
}

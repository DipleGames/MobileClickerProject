using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/BladeRain")]
public sealed class BladeRain : SkillEffect
{
    [SerializeField, Min(1)] private int _hitCount = 5; // 한 번의 시전으로 가하는 타격 수다.
    [SerializeField, Min(0.01f)] private float _hitInterval = 0.2f; // 연속 타격 사이의 게임 시간(초)이다.

    public int HitCount => _hitCount;

    /// <summary>시전 시 한 타의 피해와 후속 타격음을 정하고 연속 공격을 시작한다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        SkillManager.Instance.StartCoroutine(ApplyHitsRoutine(CalculateHitDamage(skill), skill.Config.skill_SFX));
    }

    /// <summary>매 타격에 진동을 요청하고 시전음이 재생된 첫 타 이후부터 타격음을 직접 재생한다.</summary>
    private IEnumerator ApplyHitsRoutine(double damage, AudioClip hitSound)
    {
        WaitForSeconds interval = new WaitForSeconds(_hitInterval);
        for (int i = 0; i < _hitCount; i++)
        {
            if (i > 0)
            {
                yield return interval;
                AudioManager.Instance?.PlaySoundEffect(hitSound);
            }

            HapticManager.Instance?.Vibrate(12, 70);
            StageManager.Instance.CurrentMonster.ApplyDamage(damage, DamageType.Skill);
        }
    }
}

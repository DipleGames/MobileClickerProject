using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/BladeRain")]
public sealed class BladeRain : SkillEffect
{
    [SerializeField, Min(1)] private int _hitCount = 5; // 한 번의 시전으로 가하는 타격 수다.
    [SerializeField, Min(0.01f)] private float _hitInterval = 0.2f; // 연속 타격 사이의 게임 시간(초)이다.

    public int HitCount => _hitCount;

    /// <summary>시전 시 한 타의 피해를 확정하고 스킬 매니저에서 연속 공격을 시작한다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        SkillManager.Instance.StartCoroutine(ApplyHitsRoutine(CalculateHitDamage(skill)));
    }

    /// <summary>첫 타를 즉시 적용하고 이후 타격마다 현재 스테이지의 몬스터를 다시 찾는다.</summary>
    private IEnumerator ApplyHitsRoutine(double damage)
    {
        WaitForSeconds interval = new WaitForSeconds(_hitInterval);
        for (int i = 0; i < _hitCount; i++)
        {
            if (i > 0)
            {
                yield return interval;
            }

            StageManager.Instance.CurrentMonster.ApplyDamage(damage, DamageType.Skill);
        }
    }
}

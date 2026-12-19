using System;
using System.Collections;
using UnityEngine;

/// <summary>처치 시점의 저주를 보관했다가 다음 적 한 명에게 낫이 닿는 순간 적용한다.</summary>
public static class DeathCurseStrike
{
    /// <summary>도전 대기 중 이전 적의 저주가 지워져도 유지할 일회성 공격을 만든다.</summary>
    public static Action<Monster> Prepare(CurseEffect curse, double damage)
    {
        return target => target.StartCoroutine(StrikeRoutine(target, curse, damage));
    }

    /// <summary>재사용되는 몬스터의 데이터가 바뀌면 베기를 취소하고 즉사 시에는 적중 클립 길이만큼 교체를 미룬다.</summary>
    private static IEnumerator StrikeRoutine(Monster target, CurseEffect curse, double damage)
    {
        MonsterData victim = target.currentMonsterData;
        float hitAt = Time.time + SkillEffectPlayer.PlayDeathCurseSwing(curse, target);
        while (target.currentMonsterData == victim && !target.IsDie)
        {
            if (Time.time >= hitAt)
            {
                float duration = SkillEffectPlayer.PlayCurseTrigger(curse, target);
                target.ApplyDamage(damage, DamageType.Skill, duration);
                yield break;
            }
            yield return null;
        }
        SkillEffectPlayer.CancelDeathCurseSwing(curse, target);
    }
}

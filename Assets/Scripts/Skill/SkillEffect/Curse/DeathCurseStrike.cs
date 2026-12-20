using BreakInfinity;
using System;
using System.Collections;
using UnityEngine;

/// <summary>처치 시점의 저주를 보관했다가 다음 적 한 명에게 낫이 닿는 순간 적용한다.</summary>
public static class DeathCurseStrike
{
    /// <summary>처치한 적의 저주가 지워져도 바로 다음 전투 대상에게 적용할 수 있는 일회성 공격을 만든다.</summary>
    public static Action<Monster> Prepare(CurseEffect curse, BigDouble damage)
    {
        return target => target.StartCoroutine(StrikeRoutine(target, curse, damage));
    }

    /// <summary>대상이 유지되면 저주 피해로 베고 즉사 시 적중 클립 길이만큼 교체를 미룬다.</summary>
    private static IEnumerator StrikeRoutine(Monster target, CurseEffect curse, BigDouble damage)
    {
        MonsterData victim = target.currentMonsterData;
        float hitAt = Time.time + SkillEffectPlayer.PlayDeathCurseSwing(curse, target);
        while (target.currentMonsterData == victim && !target.IsDie)
        {
            if (Time.time >= hitAt)
            {
                float duration = SkillEffectPlayer.PlayCurseTrigger(curse, target);
                target.ApplyDamage(damage, DamageType.Skill, duration, DamageSource.Curse);
                yield break;
            }
            yield return null;
        }
        SkillEffectPlayer.CancelDeathCurseSwing(curse, target);
    }
}

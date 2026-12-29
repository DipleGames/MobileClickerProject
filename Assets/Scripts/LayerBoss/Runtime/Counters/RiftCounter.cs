using UnityEngine;

/// <summary>균열의 단일 입력을 판정하고 평타 기반 추가 피해를 정산한다.</summary>
internal static class RiftCounter
{
    /// <summary>수축하는 원이 일치하는 시각 전후의 절대 오차를 구한다.</summary>
    internal static CounterResult Judge(CounterPattern pattern, float elapsed)
    {
        float error = Mathf.Abs(elapsed - pattern.targetTime);
        if (error <= pattern.perfectWindow + 0.00001f)
        {
            return CounterResult.Perfect;
        }
        return error <= pattern.goodWindow + 0.00001f ? CounterResult.Good : CounterResult.Miss;
    }

    /// <summary>터치 직전 분노와 비치명 평타를 기준으로 보호막과 방어를 통과한 피해만 적용한다.</summary>
    internal static void ApplyBonus(Monster target, CounterPattern pattern, CounterResult result, float rage)
    {
        float factor = result switch
        {
            CounterResult.Perfect => pattern.perfectDamage,
            CounterResult.Good => pattern.goodDamage,
            _ => 0f
        };
        if (factor > 0f)
        {
            target.ApplyDamage(DamageRequest.CreateRiftBonus(StatManager.Instance.Player.CalculateTapDamage(rage) * factor));
        }
    }
}

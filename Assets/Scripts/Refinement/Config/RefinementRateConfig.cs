using System;
using UnityEngine;

[Serializable]
public struct RefinementRates
{
    public const int RollRange = 10000; // 확률을 0.01% 단위로 판정하는 난수 범위다.

    [SerializeField] private float _successRate; // 재련 성공 확률(%)이다.
    [SerializeField] private float _maintainRate; // 현재 단계 유지 확률(%)이다.
    [SerializeField] private float _failureRate; // 재련 실패 확률(%)이다.

    public float SuccessRate => _successRate;
    public float MaintainRate => _maintainRate;
    public float FailureRate => _failureRate;

    /// <summary>한 단계의 성공, 유지, 실패 확률을 백분율로 보관한다.</summary>
    public RefinementRates(float successRate, float maintainRate, float failureRate)
    {
        _successRate = successRate;
        _maintainRate = maintainRate;
        _failureRate = failureRate;
    }

    /// <summary>0~9999 중 낮은 구간은 성공, 높은 구간은 실패, 그 사이는 유지로 판정한다.</summary>
    public int CalculateLevelChange(int roll)
    {
        if (roll < (int)Math.Round(_successRate * 100f))
        {
            return 1;
        }

        return roll >= RollRange - (int)Math.Round(_failureRate * 100f) ? -1 : 0;
    }
}

public sealed class RefinementRateConfig : ScriptableObject
{
    public const int MaxLevel = 30; // 재련을 더 시도할 수 없는 최종 단계다.
    [SerializeField] private RefinementRates[] _rates; // 현재 재련 단계가 배열 인덱스다.

#if UNITY_EDITOR
    /// <summary>임포터가 확인한 단계별 확률을 저장한다.</summary>
    public void SetRates(RefinementRates[] rates)
    {
        _rates = rates;
    }
#endif

    /// <summary>최종 단계를 포함한 현재 단계의 확률을 조회한다. 최종 단계의 세 값은 모두 0이다.</summary>
    public bool TryGetRates(int level, out RefinementRates rates)
    {
        rates = default;
        if (_rates == null || _rates.Length != MaxLevel + 1 || level < 0 || level > MaxLevel)
        {
            return false;
        }

        rates = _rates[level];
        return true;
    }
}

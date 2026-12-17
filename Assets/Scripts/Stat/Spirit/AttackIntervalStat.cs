using UnityEngine;

public sealed class AttackIntervalStat : StatRuntime
{
    private readonly SpiritAttackIntervalConfig _interval; // 강화 상한과 최소 공격 간격이다.
    private float _speedMultiplier = 1f; // 정령 공격속도 축복 배율이다.

    public override bool CanUpgrade => Level < _interval.maxLevel;

    /// <summary>정령의 공격 간격 설정을 연결한다.</summary>
    public AttackIntervalStat(SpiritAttackIntervalConfig config) : base(config)
    {
        _interval = config;
    }

    /// <summary>공격속도 축복이 바뀔 때만 변경을 알린다.</summary>
    public void SetBuffMultiplier(float multiplier)
    {
        if (_speedMultiplier == multiplier)
        {
            return;
        }

        _speedMultiplier = multiplier;
        NotifyStatChanged();
    }

    /// <summary>레벨별 공격 간격을 속도 배율로 나눈다.</summary>
    protected override double ApplyModifiers(double value)
    {
        return (float)value / _speedMultiplier;
    }

    /// <summary>공격 간격이 설정한 하한보다 짧아지지 않게 한다.</summary>
    protected override double ClampValue(double value)
    {
        return Mathf.Max(_interval.minimumInterval, (float)value);
    }
}

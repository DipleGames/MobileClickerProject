using BreakInfinity;

public sealed class AttackIntervalStat : StatRuntime
{
    private float _speedMultiplier = 1f; // 정령 공격속도 축복 배율이다.

    /// <summary>정령의 공격 간격 설정을 연결한다.</summary>
    public AttackIntervalStat(SpiritAttackIntervalConfig config) : base(config)
    {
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

    /// <summary>강화로 정해진 공격 간격에 축복을 적용해 최대 레벨에서도 공격 속도를 높인다.</summary>
    protected override BigDouble ApplyModifiers(BigDouble value)
    {
        return value / _speedMultiplier;
    }
}

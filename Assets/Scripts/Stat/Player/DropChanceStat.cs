using BreakInfinity;

/// <summary>골드 드롭 확률에만 축복을 적용한다.</summary>
public sealed class DropChanceStat : StatRuntime
{
    private float _buffMultiplier = 1f; // 드롭 확률 축복 배율이다.

    /// <summary>드롭 확률의 성장 설정을 연결한다.</summary>
    public DropChanceStat(DropConfig config) : base(config)
    {
    }

    /// <summary>드롭 확률 축복을 교체하고 변경을 알린다.</summary>
    public void SetBuffMultiplier(float multiplier)
    {
        _buffMultiplier = multiplier;
        NotifyStatChanged();
    }

    /// <summary>기존 확률 계산의 float 정밀도로 축복을 곱한다.</summary>
    protected override BigDouble ApplyModifiers(BigDouble value)
    {
        return (float)value.ToDouble() * _buffMultiplier;
    }

    /// <summary>드롭 확률을 최대 100%로 제한한다.</summary>
    protected override BigDouble ClampValue(BigDouble value)
    {
        return BigDouble.Min(100, value);
    }
}

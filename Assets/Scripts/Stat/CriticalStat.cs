using BreakInfinity;

/// <summary>치명타 확률과 피해 배율에 유물의 추가 수치를 적용한다.</summary>
public sealed class CriticalStat : StatRuntime
{
    private double _artifactBonus; // 확률은 %p, 피해는 강화 배율에 곱할 증가 비율이다.

    /// <summary>치명타 확률 또는 피해 배율 설정을 연결한다.</summary>
    public CriticalStat(UpgradeableConfig config) : base(config)
    {
    }

    /// <summary>치명타 확률에는 %p를 더하고 피해는 유물의 합산 비율만큼 증가시킨다.</summary>
    protected override BigDouble ApplyModifiers(BigDouble value)
    {
        return Config is CriticalChanceConfig or SpiritCriticalChanceConfig
            ? value + _artifactBonus
            : ApplyDamageBonus(value, _artifactBonus);
    }

    /// <summary>전투와 전투력에서 강화된 치명타 피해 배율에 유물 합계를 한 번만 곱한다.</summary>
    internal static BigDouble ApplyDamageBonus(BigDouble multiplier, double bonus)
    {
        return multiplier * (1d + bonus);
    }

    /// <summary>용사와 정령의 치명타 확률만 0~100%로 제한하고 치명타 피해 배율은 유지한다.</summary>
    protected override BigDouble ClampValue(BigDouble value)
    {
        if (Config is CriticalChanceConfig or SpiritCriticalChanceConfig)
        {
            return BigDouble.Min(100d, BigDouble.Max(0d, value));
        }
        return value;
    }

    /// <summary>유물 보너스를 교체하고 변경을 알린다.</summary>
    public void SetArtifactBonus(double bonus)
    {
        _artifactBonus = bonus;
        NotifyStatChanged();
    }
}

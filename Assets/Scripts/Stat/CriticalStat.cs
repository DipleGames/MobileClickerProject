using BreakInfinity;

/// <summary>치명타 확률과 피해 배율에 유물의 추가 수치를 적용한다.</summary>
public sealed class CriticalStat : StatRuntime
{
    private double _artifactBonus; // 확률에는 퍼센트 포인트, 피해에는 배율을 더한다.

    /// <summary>치명타 확률 또는 피해 배율 설정을 연결한다.</summary>
    public CriticalStat(UpgradeableConfig config) : base(config)
    {
    }

    /// <summary>레벨별 수치에 유물 보너스를 더한다.</summary>
    protected override BigDouble ApplyModifiers(BigDouble value)
    {
        return value + _artifactBonus;
    }

    /// <summary>유물 보너스를 교체하고 변경을 알린다.</summary>
    public void SetArtifactBonus(double bonus)
    {
        _artifactBonus = bonus;
        NotifyStatChanged();
    }
}

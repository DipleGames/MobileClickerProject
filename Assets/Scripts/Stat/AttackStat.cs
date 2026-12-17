/// <summary>용사와 정령의 공격력에 출처별 배율을 적용한다.</summary>
public sealed class AttackStat : StatRuntime
{
    private double _refineMultiplier = 1; // 용사의 재련 배율이다.
    private double _buffMultiplier = 1; // 공격력 축복 배율이다.
    private double _artifactMultiplier = 1; // 유물 공격력 배율이다.

    public double UnbuffedValue => UpgradedValue * _refineMultiplier * _artifactMultiplier;

    /// <summary>용사 또는 정령의 공격력 설정을 연결한다.</summary>
    public AttackStat(UpgradeableConfig config) : base(config)
    {
    }

    /// <summary>재련, 축복, 유물 순서대로 공격력에 곱한다.</summary>
    protected override double ApplyModifiers(double value)
    {
        return value * _refineMultiplier * _buffMultiplier * _artifactMultiplier;
    }

    /// <summary>재련 단계에 해당하는 배율을 적용한다.</summary>
    public void SetRefineMultiplier(double multiplier)
    {
        _refineMultiplier = multiplier;
        NotifyStatChanged();
    }

    /// <summary>공격력 축복 배율을 교체한다.</summary>
    public void SetBuffMultiplier(double multiplier)
    {
        _buffMultiplier = multiplier;
        NotifyStatChanged();
    }

    /// <summary>유물 공격력 배율을 교체한다.</summary>
    public void SetArtifactMultiplier(double multiplier)
    {
        _artifactMultiplier = multiplier;
        NotifyStatChanged();
    }
}

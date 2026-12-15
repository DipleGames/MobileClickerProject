using UnityEngine;

/// <summary>용사와 정령의 레벨별 공격력에 재련, 축복, 유물 배율을 순서대로 적용한다.</summary>
public abstract class AttackStat<T, TConfig> : UpgradeableStat<T, TConfig>
    where T : MonoBehaviour
    where TConfig : UpgradeableConfig
{
    private double _buffMultiplier = 1d; // 이 스탯에 적용된 공격력 축복 배율이다.
    private double _artifactMultiplier = 1d; // 이 스탯에 적용된 유물 피해 배율이다.

    protected abstract double BaseAttack { get; }
    protected abstract double AttackMultiplier { get; }
    protected virtual double RefineMultiplier => 1d;
    protected virtual bool NotifyOnSameMultiplier => false;

    public override double CurrentValue => StatCalculator.CalculateExponentialValue(BaseAttack, AttackMultiplier, Level)
        * RefineMultiplier * _buffMultiplier * _artifactMultiplier;

    /// <summary>각 매니저가 기존 자료형으로 받은 공격력 축복 배율을 적용한다.</summary>
    protected void ApplyBuffMultiplier(double multiplier)
    {
        SetModifier(ref _buffMultiplier, multiplier, NotifyOnSameMultiplier);
    }

    /// <summary>유물 피해 배율을 교체하고 해당 공격력 스탯의 변경을 알린다.</summary>
    public void SetArtifactMultiplier(double multiplier)
    {
        SetModifier(ref _artifactMultiplier, multiplier, NotifyOnSameMultiplier);
    }
}

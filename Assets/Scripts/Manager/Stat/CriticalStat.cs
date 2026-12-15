using UnityEngine;

/// <summary>치명타 확률과 피해 배율의 레벨별 수치에 각 스탯의 유물 보너스를 더한다.</summary>
public abstract class CriticalStat<T, TConfig> : UpgradeableStat<T, TConfig>
    where T : MonoBehaviour
    where TConfig : UpgradeableConfig
{
    private double _artifactBonus; // 확률은 퍼센트 포인트, 피해는 배율에 더하는 값이다.

    protected abstract float BaseValue { get; }
    protected abstract float IncreasePerLevel { get; }

    public override double CurrentValue => StatCalculator.CalculateLinearValue(BaseValue, IncreasePerLevel, Level) + _artifactBonus;

    /// <summary>이 스탯의 유물 보너스를 설정하고 동일한 값이라도 변경을 알린다.</summary>
    public void SetArtifactBonus(double bonus)
    {
        SetModifier(ref _artifactBonus, bonus, notifyIfUnchanged: true);
    }

    /// <summary>백분율로 치명타를 판정한다. 0% 이하와 100% 이상에서는 난수를 뽑지 않는다.</summary>
    protected static bool RollCriticalChance(double chance)
    {
        if (chance <= 0d || (chance < 100d && Random.value >= chance / 100d))
        {
            return false;
        }

        return true;
    }
}

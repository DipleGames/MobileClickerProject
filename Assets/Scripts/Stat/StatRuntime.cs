using BreakInfinity;
using System;

/// <summary>강화 레벨과 외부 효과를 분리해 관리하는 한 개의 스탯이다.</summary>
public class StatRuntime : IUpgradeable, ISaveableStat
{
    public UpgradeableConfig Config { get; }
    public int Level { get; private set; } = 1;
    public int MaxLevel => Config.MaxLevel;
    // 상한을 넘긴 이전 저장 레벨은 Level에 보존하고 전투와 표시에는 적용 가능한 레벨만 사용한다.
    public int EffectiveLevel => Math.Min(Level, LevelLimit);
    private int LevelLimit => MaxLevel > 0 ? MaxLevel : int.MaxValue;
    public bool CanUpgrade => Level < LevelLimit;
    public BigDouble UpgradeCost => CostCalculator.CalculateExponentialCost(Config.BaseUpgradeCost, Config.UpgradeCostMultiplier, Level);

    public BigDouble UpgradedValue => ClampValue(Config.CalculateLevelValue(EffectiveLevel));
    public BigDouble CurrentValue => ClampValue(ApplyModifiers(Config.CalculateLevelValue(EffectiveLevel)));

    public event Action OnLevelChanged; // 강화 행에 레벨 변경을 알린다.
    public event Action OnStatChanged; // 전투 수치에 영향을 주는 레벨과 보정 변경을 알린다.

    /// <summary>레벨별 수치와 비용을 계산할 설정을 연결한다.</summary>
    public StatRuntime(UpgradeableConfig config)
    {
        Config = config != null ? config : throw new ArgumentNullException(nameof(config));
    }

    /// <summary>1회는 다음 단계의 정가를, 일괄 강화는 잔액과 상한 안에서 가능한 수량과 합계를 반환한다.</summary>
    public (int Levels, BigDouble Cost) GetUpgradeQuote(StatUpgradeMode mode, BigDouble gold)
    {
        if (!CanUpgrade)
        {
            return default;
        }

        if (mode == StatUpgradeMode.Single)
        {
            return (1, UpgradeCost);
        }

        int remaining = LevelLimit - Level;
        int limit = mode == StatUpgradeMode.Ten ? Math.Min(10, remaining) : remaining;
        return CostCalculator.CalculateAffordableUpgrades(
            Config.BaseUpgradeCost, Config.UpgradeCostMultiplier, Level, limit, gold);
    }

    /// <summary>강화 후 스탯을 유물과 축복 보정 없이 미리 계산한다.</summary>
    public BigDouble GetValueAfterUpgrade(int levels)
    {
        int targetLevel = EffectiveLevel + Math.Clamp(levels, 0, LevelLimit - EffectiveLevel);
        return ClampValue(Config.CalculateLevelValue(targetLevel));
    }

    /// <summary>결제한 단계만큼 올리고 레벨과 스탯 변경을 한 번씩 알린다.</summary>
    public void Upgrade(int levels)
    {
        if (levels > 0 && levels <= LevelLimit - Level)
        {
            SetLevel(Level + levels);
        }
    }

    /// <summary>구버전의 0레벨은 게임에서 1레벨로 적용하고 화면과 전투에 알린다.</summary>
    public void SetLevel(int level)
    {
        Level = Math.Max(1, level);
        OnLevelChanged?.Invoke();
        NotifyStatChanged();
    }

    /// <summary>외부 보정이 없는 스탯은 레벨 수치를 그대로 사용한다.</summary>
    protected virtual BigDouble ApplyModifiers(BigDouble value)
    {
        return value;
    }

    /// <summary>상한이나 하한이 있는 스탯은 모든 계산이 끝난 후 값을 제한한다.</summary>
    protected virtual BigDouble ClampValue(BigDouble value)
    {
        return value;
    }

    /// <summary>실제 수치를 사용하는 구독자에게 변경을 알린다.</summary>
    protected void NotifyStatChanged()
    {
        OnStatChanged?.Invoke();
    }
}

using System;

public class CriticalChanceManager : CriticalStat<CriticalChanceManager, CriticalChanceConfig>
{
    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateCriticalChanceUpgradeUI;
    protected override float BaseValue => _config.baseChance;
    protected override float IncreasePerLevel => _config.chanceBonus;

    /// <summary>용사의 현재 치명타 확률로 이번 공격을 판정한다.</summary>
    public bool IsCritical()
    {
        return RollCriticalChance(CurrentValue);
    }
}

using System;

public class SpiritCriticalChanceManager : CriticalStat<SpiritCriticalChanceManager, SpiritCriticalChanceConfig>
{
    private double _buffMultiplier = 1d; // 변경 알림을 위해 보관하며 확률 계산에는 적용하지 않는다.

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateSpiritCriticalChanceLevelUpgradeUI;
    protected override float BaseValue => _config.baseChance;
    protected override float IncreasePerLevel => _config.chanceBonus;

    /// <summary>정령 치명타 확률의 축복 배율이 바뀌면 변경을 알린다.</summary>
    public void SetBuffMultiplier(float multiplier)
    {
        SetModifier(ref _buffMultiplier, multiplier);
    }

    /// <summary>정령의 현재 치명타 확률로 이번 공격을 판정한다.</summary>
    public bool IsCritical()
    {
        return RollCriticalChance(CurrentValue);
    }
}

using System;

public class SpiritCriticalValueManager : CriticalStat<SpiritCriticalValueManager, SpiritCriticalValueConfig>
{
    private double _buffMultiplier = 1d; // 변경 알림을 위해 보관하며 피해 배율 계산에는 적용하지 않는다.

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateSpiritCriticalValueLevelUpgradeUI;
    protected override float BaseValue => _config.baseValue;
    protected override float IncreasePerLevel => _config.valueBonus;

    /// <summary>정령 치명타 피해의 축복 배율이 바뀌면 변경을 알린다.</summary>
    public void SetBuffMultiplier(float multiplier)
    {
        SetModifier(ref _buffMultiplier, multiplier);
    }
}

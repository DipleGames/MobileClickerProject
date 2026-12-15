using System;

public class AttackManager : AttackStat<AttackManager, AttackConfig>
{
    private double _refineMultiplier = 1d; // 용사 공격력에만 적용하는 재련 배율이다.

    protected override Action UpdateUI => ViewContainer.Instance.menuView.UpdateAttackLevelUpgradeUI;
    protected override double BaseAttack => _config.baseAttack;
    protected override double AttackMultiplier => _config.attackMultiplier;
    protected override double RefineMultiplier => _refineMultiplier;
    protected override bool NotifyOnSameMultiplier => true;

    /// <summary>용사의 재련 배율을 설정하고 공격력 변경을 알린다.</summary>
    public void SetRefineMultiplier(double multiplier)
    {
        SetModifier(ref _refineMultiplier, multiplier, NotifyOnSameMultiplier);
    }

    /// <summary>용사 공격력 축복 배율을 설정하고 변경을 알린다.</summary>
    public void SetBuffMultiplier(double multiplier)
    {
        ApplyBuffMultiplier(multiplier);
    }
}

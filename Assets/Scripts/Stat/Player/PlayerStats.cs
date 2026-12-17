using System;
using UnityEngine;

[Serializable]
public sealed class PlayerStats : StatGroup
{
    [SerializeField] private AttackConfig _attack; // 용사 공격력 설정이다.
    [SerializeField] private AbilityConfig _ability; // 주문력 설정이다.
    [SerializeField] private DropConfig _dropChance; // 골드 드롭 확률 설정이다.
    [SerializeField] private CriticalChanceConfig _criticalChance; // 치명타 확률 설정이다.
    [SerializeField] private CriticalValueConfig _criticalDamage; // 치명타 피해 배율 설정이다.

    public AttackStat Attack { get; private set; }
    public StatRuntime Ability { get; private set; }
    public DropChanceStat DropChance { get; private set; }
    public CriticalStat CriticalChance { get; private set; }
    public CriticalStat CriticalDamage { get; private set; }

    /// <summary>용사의 스탯을 생성하고 플레이어 저장 ID에 연결한다.</summary>
    internal void Initialize()
    {
        Attack = Register(new AttackStat(_attack));
        Ability = Register(new StatRuntime(_ability));
        DropChance = Register(new DropChanceStat(_dropChance));
        CriticalChance = Register(new CriticalStat(_criticalChance));
        CriticalDamage = Register(new CriticalStat(_criticalDamage));
        RequireLegacyStats(SaveData.LegacyPlayerCount);
    }

    /// <summary>기본 탭 피해를 계산하고 실제 공격에서는 전달받은 분노와 치명타를 반영한다.</summary>
    public double CalculateTapDamage(float rageMultiplier = 1, bool isCritical = false)
    {
        double criticalMultiplier = isCritical ? CriticalDamage.CurrentValue : 1;
        return DamageCalculator.CalculateBasicAttackDamage(
            Attack.CurrentValue, rageMultiplier, 1, criticalMultiplier);
    }
}

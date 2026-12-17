using System;
using UnityEngine;

[Serializable]
public sealed class SpiritStats : StatGroup
{
    [SerializeField] private SpiritAttackPowerConfig _attack; // 정령 공격력 설정이다.
    [SerializeField] private SpiritAttackIntervalConfig _attackInterval; // 공격 간격과 강화 상한 설정이다.
    [SerializeField] private SpiritCriticalChanceConfig _criticalChance; // 정령 치명타 확률 설정이다.
    [SerializeField] private SpiritCriticalValueConfig _criticalDamage; // 정령 치명타 피해 배율 설정이다.

    public AttackStat Attack { get; private set; }
    public AttackIntervalStat AttackInterval { get; private set; }
    public CriticalStat CriticalChance { get; private set; }
    public CriticalStat CriticalDamage { get; private set; }

    /// <summary>정령의 스탯을 생성하고 정령 저장 ID에 연결한다.</summary>
    internal void Initialize()
    {
        Attack = Register(new AttackStat(_attack));
        AttackInterval = Register(new AttackIntervalStat(_attackInterval));
        CriticalChance = Register(new CriticalStat(_criticalChance));
        CriticalDamage = Register(new CriticalStat(_criticalDamage));
        RequireLegacyStats(SaveData.LegacySpiritCount);
    }
}

using BreakInfinity;
using System;
using UnityEngine;

[Serializable]
public sealed class PlayerStats : StatGroup
{
    [SerializeField] private AttackConfig _attack; // 용사 공격력 설정이다.
    [SerializeField] private RageConfig _rage; // 로비와 전투에서 공통으로 사용하는 분노 게이지 설정이다.
    [SerializeField] private AbilityConfig _ability; // 주문력 설정이다.
    [SerializeField] private DropConfig _dropChance; // 골드 드롭 확률과 스테이지별 지급액 설정이다.
    [SerializeField] private CriticalChanceConfig _criticalChance; // 치명타 확률 설정이다.
    [SerializeField] private CriticalValueConfig _criticalDamage; // 치명타 피해 배율 설정이다.

    public AttackStat Attack { get; private set; }
    internal RageConfig Rage => _rage;
    public StatRuntime Ability { get; private set; }
    public DropChanceStat DropChance { get; private set; }
    public CriticalStat CriticalChance { get; private set; }
    public CriticalStat CriticalDamage { get; private set; }
    public double FinalDamageMultiplier { get; internal set; } = 1d; // 영혼의 각인이 용사와 스킬, 정령 피해에 주는 공통 배율이다.

    public StageGoldScaling GoldScaling => _dropChance.GetGoldScaling(); // 전투와 오프라인 보상이 공유하는 골드 성장 규칙이다.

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

    private double _attackPenalty; // 재련 비용과 영구 스탯에 영향을 주지 않는 전투 중 공격력 감소율이다.
    public event Action TapDamageModifierChanged; // 공격 약화가 바뀌면 탭 피해 HUD를 갱신한다.

    /// <summary>전투용 공격력 감소율이 달라질 때만 탭 피해 갱신을 알린다.</summary>
    public void SetAttackPenalty(double ratio)
    {
        ratio = Math.Clamp(ratio, 0d, 1d);
        if (_attackPenalty != ratio)
        {
            _attackPenalty = ratio;
            TapDamageModifierChanged?.Invoke();
        }
    }

    /// <summary>약화된 공격력과 분노·치명타·최종 피해 배율을 전달해 방어력 적용 전 탭 피해를 구한다.</summary>
    public BigDouble CalculateTapDamage(float rageMultiplier = 1, bool isCritical = false)
    {
        BigDouble criticalMultiplier = isCritical ? CriticalDamage.CurrentValue : BigDouble.One;
        BigDouble attackPower = Attack.CurrentValue * (1d - _attackPenalty);
        return DamageCalculator.CalculateBasicAttackDamage(
            attackPower,
            rageMultiplier,
            criticalMultiplier,
            FinalDamageMultiplier);
    }
}

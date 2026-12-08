using System.Collections.Generic;

/// <summary>
/// 해금된 유물에서 합산한 추가 효과를 읽기 전용으로 보관한다.
/// </summary>
public sealed class ArtifactEffectSummary
{
    private readonly Dictionary<ArtifactEffectType, double> _bonuses; // 종류별 추가 효과의 합계다. 0.1은 10% 증가 또는 감소를 뜻한다.

    public double AttackPowerBonus => GetBonus(ArtifactEffectType.AttackPower);
    public double CriticalChanceBonus => GetBonus(ArtifactEffectType.CriticalChance);
    public double CriticalDamageBonus => GetBonus(ArtifactEffectType.CriticalDamage);
    public double GoldGainBonus => GetBonus(ArtifactEffectType.GoldGain);
    public double SpiritDamageBonus => GetBonus(ArtifactEffectType.SpiritDamage);
    public double SkillDamageBonus => GetBonus(ArtifactEffectType.SkillDamage);
    public double SkillCooldownReduction => GetBonus(ArtifactEffectType.SkillCooldown);
    public double OfflineRewardBonus => GetBonus(ArtifactEffectType.OfflineReward);

    /// <summary>
    /// 매니저가 계산한 합계를 복사해 이후 집계 변경과 독립적인 결과를 만든다.
    /// </summary>
    internal ArtifactEffectSummary(IDictionary<ArtifactEffectType, double> bonuses = null)
    {
        _bonuses = bonuses == null ? new Dictionary<ArtifactEffectType, double>() : new Dictionary<ArtifactEffectType, double>(bonuses);
    }

    /// <summary>
    /// 지정한 종류의 추가 효과 합계를 반환하며 효과가 없으면 0을 반환한다.
    /// </summary>
    public double GetBonus(ArtifactEffectType type)
    {
        return _bonuses.TryGetValue(type, out double bonus) ? bonus : 0d;
    }
}

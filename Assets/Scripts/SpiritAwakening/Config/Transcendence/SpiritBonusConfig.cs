using UnityEngine;

/// <summary>첫 번째와 세 번째 슬롯의 조건부 피해 증가 설정이다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Transcendence Bonus")]
public sealed class SpiritBonusConfig : SpiritOptionConfig
{
    /// <summary>증폭 성공마다 최초 보너스의 10%를 단리로 더한다.</summary>
    public override double CalculateDamagePercent(int level)
    {
        return BasePercent + (double)BasePercent * Mathf.Max(0, level) / 10d;
    }
}

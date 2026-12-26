using UnityEngine;

/// <summary>재련석을 적용한 시도의 실패 확률 일부를 성공 확률로 옮긴다.</summary>
[CreateAssetMenu(menuName = "Item/Effects/Refinement Stone")]
public sealed class RefinementStoneEffect : ItemEffect, IRefinementRateEffect
{
    [SerializeField, Min(0f)] private float _rateBonus = 3f; // 실패에서 성공으로 옮기는 확률(%p)이다.

    public float RateBonus => _rateBonus;

    /// <summary>아이템 설명의 {bonus}를 재련 판정에서 사용하는 확률 보정값으로 바꾼다.</summary>
    internal override string FormatDescription(string description)
    {
        return description?.Replace("{bonus}", RateBonus.ToString("0.##"));
    }

    /// <summary>기본 확률표와 유지 확률을 그대로 두고 이번 시도의 성공 및 실패 확률을 보정한다.</summary>
    public RefinementRates ApplyBonus(RefinementRates rates)
    {
        return new RefinementRates(rates.SuccessRate + RateBonus, rates.MaintainRate, rates.FailureRate - RateBonus);
    }
}

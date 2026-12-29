using BreakInfinity;
using System;

/// <summary>실전과 밸런스 시뮬레이터가 공유하는 보스 방어력 규칙이다.</summary>
public static class StageDefense
{
    public const int BaseLayerDefensePercent = 20; // 등급 설정이 없는 계층 보스의 기본 방어력이다.

    /// <summary>치명타까지 계산된 용사 평타에서 대상의 방어력(%)만큼 피해를 줄인다.</summary>
    public static BigDouble ApplyToHeroAttack(BigDouble damage, int defensePercent)
    {
        if (defensePercent <= 0)
        {
            return damage;
        }
        return damage * ((100 - Math.Min(defensePercent, 100)) / 100d);
    }
}

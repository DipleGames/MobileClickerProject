using UnityEngine;

/// <summary>용사와 정령의 기본 공격에 공통으로 적용하는 치명타 판정이다.</summary>
public static class CriticalHitChance
{
    /// <summary>0% 이하와 100% 이상에서는 난수를 사용하지 않고 치명타를 판정한다.</summary>
    public static bool Roll(double percent)
    {
        if (percent >= 100d)
        {
            return true;
        }

        return percent > 0d && Random.value < percent / 100d;
    }
}

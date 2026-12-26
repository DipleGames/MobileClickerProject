using System;
using BreakInfinity;
using UnityEngine;

/// <summary>궤적을 정하는 전략에서 공통 풀과 초월탄 출처를 공유한다.</summary>
[Serializable]
public abstract class SpiritProjectileAction : SpiritAbilityAction
{
    /// <summary>탄환을 가져온 경우에만 발사음을 재생하고 초월 피해로 발사한다.</summary>
    protected void LaunchProjectile(Monster target, BigDouble damage, ISpiritProjectileVisual visual, float arc, Vector2 origin)
    {
        SpiritProjectile shot = PoolManager.Instance.Get<SpiritProjectile>();
        if (shot != null)
        {
            PlayStrike();
            shot.LaunchAbility(target, damage, visual, arc, origin);
        }
    }
}

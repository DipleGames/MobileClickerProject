using System;
using BreakInfinity;
using UnityEngine;

/// <summary>분신의 현재 위치에서 두 갈래의 탄도를 만든다.</summary>
[Serializable]
public sealed class PhantomShotAction : SpiritProjectileAction
{
    [SerializeField] private SpiritManaVisual _visual = new(); // 본체와 구분할 환영탄과 적중 클립이다.
    [SerializeField] private float _arc = 64f; // 좌우 환영이 쏘는 탄환의 휘어짐이다.

    /// <summary>본체 주위의 소환 대형을 환영 표시와 발사점에서 공유한다.</summary>
    internal static Vector2 GetOrigin(int index)
    {
        float side = index % 2 == 0 ? -1f : 1f;
        return new Vector2(side * 67f, 71f + 6f * Mathf.Sin(Time.time * 5f + side));
    }

    /// <summary>분신마다 서로 다른 방향으로 휘어지는 탄환을 발사한다.</summary>
    public override void Execute(Monster target, BigDouble damage, int index, SpiritAbilityGraphic effects)
    {
        LaunchProjectile(target, damage, _visual, index % 2 == 0 ? _arc : -_arc, GetOrigin(index));
    }
}

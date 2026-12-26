using System;
using BreakInfinity;
using UnityEngine;

/// <summary>기존 정령 투사체 풀과 탄도 연출을 사용하는 초월 공격이다.</summary>
[Serializable]
public sealed class ProjectileAction : SpiritProjectileAction
{
    [SerializeField] private SpiritManaVisual _visual = new(); // 투사체 이미지와 도착 시 재생할 연출이다.
    [SerializeField] private float _arc = 65f; // 첫 투사체의 포물선 높이다.
    [SerializeField] private float _arcStep; // 발사 순서별 높이 차이로 연속 탄의 궤적을 분리한다.
    [SerializeField, Min(0f)] private float _radius; // 0이면 정령에서 바로 발사하고 그 외에는 부채꼴로 대기한다.
    [SerializeField, Range(0f, 180f)] private float _spread = 84f; // 정령 위에서 대형이 벌어지는 전체 각도다.

    /// <summary>대기 중인 마력구와 발사된 탄이 공유하는 정령 기준 위치를 구한다.</summary>
    internal Vector2 GetOrigin(int index)
    {
        float fraction = Count > 1 ? index / (Count - 1f) : 0.5f;
        float angle = (90f + (0.5f - fraction) * _spread) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _radius;
    }

    /// <summary>첫 탄을 발사하기 전에 부채꼴 위치에 각 탄의 빛을 모은다.</summary>
    public override void Prepare(Monster target, SpiritAbilityGraphic effects)
    {
        base.Prepare(target, effects);
        if (effects != null && _radius > 0f)
        {
            effects.FormVolley(target, this);
        }
    }

    /// <summary>순서에 맞는 대기 구슬을 지우고 그 자리에서 실제 투사체를 발사한다.</summary>
    public override void Execute(Monster target, BigDouble damage, int index, SpiritAbilityGraphic effects)
    {
        if (effects != null && _radius > 0f)
        {
            effects.ReleaseOrb(index);
        }
        LaunchProjectile(target, damage, _visual, _arc + _arcStep * index, GetOrigin(index));
    }
}

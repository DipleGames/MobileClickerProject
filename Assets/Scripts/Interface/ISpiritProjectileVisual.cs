using UnityEngine;

/// <summary>피해 판정과 별도로 정령 투사체가 그릴 이미지와 적중 연출만 제공한다.</summary>
public interface ISpiritProjectileVisual
{
    Sprite Projectile { get; }
    float ProjectileWidth { get; }

    /// <summary>현재 대상의 실제 접촉점에서 적중 연출을 재생한다.</summary>
    void PlayImpact(Monster target, Vector3 contact);
}

using System;
using UnityEngine;

/// <summary>스킬 등록 및 장착과 독립적으로 사용할 마력탄의 이미지와 적중 클립이다.</summary>
[Serializable]
public sealed class SpiritManaVisual : ISpiritProjectileVisual
{
    [SerializeField] private Sprite _projectile; // 방출 또는 폭주에 사용할 정령탄이다.
    [SerializeField, Min(1f)] private float _width = 180f; // 투사체 표시 폭이다.
    [SerializeField] private AnimationClip _impact; // 현재 대상에 재생할 폭발 클립이다.
    [SerializeField] private Vector2 _size = new(200f, 200f); // 적중 연출 크기다.
    [SerializeField, Min(0.01f)] private float _speed = 1f; // 적중 클립 재생 속도다.

    public Sprite Projectile => _projectile;
    public float ProjectileWidth => _width;

    /// <summary>시전이나 스킬 피해 판정 없이 공용 연출 풀에 타격 클립만 전달한다.</summary>
    public void PlayImpact(Monster target, Vector3 contact)
    {
        RectTransform body = (RectTransform)target.transform;
        SkillEffectPlayer.PlayStrike(_impact, body, body.InverseTransformPoint(contact), _size, _speed);
    }
}

using System;
using UnityEngine;

/// <summary>정령 강림의 각성 조건과 별개로 발사 피해와 연출만 정의한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Avatar")]
public sealed class SpiritManaAvatar : SpiritAwakeningFeature
{
    [SerializeField, Min(0f)] private float _damagePercent = 300f; // 치명타 전 정령 일반 공격력에 대한 한 발의 피해율이다.
    [SerializeField] private SpiritManaVisual _visual = new(); // 정령 강림 탄과 명중 연출이다.
    [SerializeField, Min(1)] private int _seconds = 5; // 초당 한 번씩 공격하는 소환 지속시간이다.
    [SerializeField] private AnimationClip _summon; // 폭주할 때 전투 영역에 표시할 소환물이다.
    [SerializeField] private Vector2 _size = new(400f, 400f); // 불새 표시와 부리의 발사점 계산에 쓰는 크기다.
    [SerializeField] private Vector2 _offset = new(-417f, 110f); // 대상 중심에서 소환물까지의 거리다.
    [SerializeField] private Vector2 _muzzle = new(45f / 192f, 1f / 192f); // 소환물 중심을 기준으로 한 발사점 비율이다.

    public double DamageMultiplier => _damagePercent / 100d;
    public SpiritManaVisual Visual => _visual;
    public int Seconds => _seconds;
    public override string Description => $"폭주 시 {_seconds}초간 정령 소환\n매초 {_damagePercent}% 피해";

    /// <summary>다음 마력 방출부터 정령 강림을 사용할 수 있게 한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        effects.Mana.Attacks.Avatar = this;
        return null;
    }

    /// <summary>현재 전투 영역에 강림을 재생하고 소환물의 발사점을 같은 좌표계로 돌려준다.</summary>
    public Vector2 PlaySummon(RectTransform target)
    {
        RectTransform arena = (RectTransform)target.parent;
        Vector2 center = arena.InverseTransformPoint(target.TransformPoint(target.rect.center));
        Vector2 position = center + _offset;
        if (_summon != null)
        {
            SkillEffectPlayer.PlayStrike(_summon, arena, position, _size, _summon.length / _seconds);
        }
        return position + Vector2.Scale(_size, _muzzle);
    }
}

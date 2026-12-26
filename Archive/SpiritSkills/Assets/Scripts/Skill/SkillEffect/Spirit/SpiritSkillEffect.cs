using BreakInfinity;
using UnityEngine;

/// <summary>정령 계열이 공유하는 투사체와 소환 공격을 처리한다.</summary>
public abstract class SpiritSkillEffect : SkillEffect, ISpiritProjectileVisual
{
    [SerializeField] private Sprite _projectile; // 투사체를 사용하는 스킬만 지정하는 탄 이미지다.
    [SerializeField, Min(1f)] private float _projectileWidth = 160f; // 2:1 투사체의 표시 폭이다.
    public Sprite Projectile => _projectile;
    public float ProjectileWidth => _projectileWidth;
    public virtual int HitCount => 1;

    /// <summary>기존 정령 스킬의 탄이 도착하면 스킬 설정의 타격 클립을 재생한다.</summary>
    public void PlayImpact(Monster target, Vector3 contact)
    {
        SkillEffectPlayer.PlayImpact(this, target, contact);
    }

    /// <summary>스킬별 공격을 실행하기 전에 정령 공격력 기준 피해를 한 번만 계산한다.</summary>
    public sealed override void Execute(SkillRuntime skill)
    {
        HapticManager.Instance?.Vibrate(24, 110);
        Attack(CalculateHitDamage(skill));
    }

    /// <summary>시전 당시의 피해로 개별 정령 스킬을 발동한다.</summary>
    protected abstract void Attack(BigDouble damage);

    /// <summary>시전한 자리에 소환물을 고정하고 클립의 1초 반복에 맞춰 여섯 번 발사한다.</summary>
    protected void StartSummonAttack(BigDouble damage, Vector2 muzzle)
    {
        RectTransform target = (RectTransform)StageManager.Instance.CurrentMonster.transform;
        Transform arena = target.parent;
        Vector2 center = arena.InverseTransformPoint(target.TransformPoint(target.rect.center));
        Vector2 origin = center + EffectOffset + Vector2.Scale(EffectSize, muzzle);
        SkillManager.Instance.StartRepeatedAttack(6, 1f, _ =>
        {
            LaunchProjectile(damage, arena.TransformPoint(origin), muzzle.x * 130f);
        });
    }

    /// <summary>정령이나 소환물의 발사점에서 스킬 전용 탄과 명중 연출을 함께 전달한다.</summary>
    public void LaunchProjectile(BigDouble damage, Vector3? origin = null, float arc = 0f)
    {
        SpiritProjectile shot = PoolManager.Instance.Get<SpiritProjectile>();
        shot.LaunchSkill(StageManager.Instance.CurrentMonster, damage, this, origin, arc);
    }
}

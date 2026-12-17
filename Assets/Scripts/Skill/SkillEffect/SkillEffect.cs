using UnityEngine;

public abstract class SkillEffect : ScriptableObject
{
    public AnimationClip effectClip;
    [SerializeField] private Vector2 _effectSize = new Vector2(500f, 500f);
    [SerializeField] private Vector2 _effectOffset;
    [SerializeField, Min(0.1f)] private float _effectSpeed = 1f;
    [SerializeField] private AnimationClip _impactClip; // 적중 시 추가로 표시할 이펙트 애니메이션이다.
    [SerializeField] private Vector2 _impactSize = new Vector2(250f, 250f); // 적중 이펙트의 화면 크기다.
    [SerializeField] private Vector2 _impactOffset; // 몬스터 기준 적중 이펙트의 위치다.
    [SerializeField, Min(0f)] private float _impactDelay; // 스킬 이펙트 시작부터 적중 이펙트까지의 실제 대기 시간이다.
    [SerializeField, Min(0.1f)] private float _impactSpeed = 1f; // 적중 이펙트 애니메이션의 재생 속도다.

    public Vector2 EffectSize => _effectSize;
    public Vector2 EffectOffset => _effectOffset;
    public float EffectSpeed => _effectSpeed;
    public AnimationClip ImpactClip => _impactClip;
    public Vector2 ImpactSize => _impactSize;
    public Vector2 ImpactOffset => _impactOffset;
    public float ImpactDelay => _impactDelay;
    public float ImpactSpeed => _impactSpeed;

    /// <summary>시전 시점의 용사 주문력과 스킬 레벨, 유물 보너스로 한 타의 기본 피해를 구한다.</summary>
    protected static double CalculateHitDamage(SkillRuntime skill)
    {
        return DamageCalculator.CalculateSkillDamage(
            skill.Config.skillMultiplier,
            StatManager.Instance.Player.Ability.CurrentValue,
            skill.Data.skillLevel,
            ArtifactManager.Instance.EffectSummary.SkillDamageBonus);
    }

    public abstract void Execute(SkillRuntime skill);
}

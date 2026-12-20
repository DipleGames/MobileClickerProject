using BreakInfinity;
using UnityEngine;

public enum SkillAnchor
{
    Body,
    Head,
    Ground,
    Spirit,
    Beam,
    Formation
}

public abstract class SkillEffect : ScriptableObject
{
    public AnimationClip effectClip;
    [SerializeField] private SkillAnchor _anchor; // 시전 위치와 대상 교체 시 유지 여부를 결정한다.
    [SerializeField] private AnimationClip _rearClip; // 필요한 스킬에만 추가하는 후경 또는 정령포 광선이다.
    [SerializeField] private Vector2 _rearSize = new(360f, 240f); // 후경의 폭과 높이이며 광선은 높이만 사용한다.
    [SerializeField, Range(0f, 1f)] private float _shakeScale; // 적중 시 화면 흔들림의 기본 강도 비율이다.
    [SerializeField] private Vector2 _effectSize = new Vector2(500f, 500f);
    [SerializeField] private Vector2 _effectOffset;
    [SerializeField, Min(0.1f)] private float _effectSpeed = 1f;
    [SerializeField] private AnimationClip _impactClip; // 적중 시 추가로 표시할 이펙트 애니메이션이다.
    [SerializeField] private Vector2 _impactSize = new Vector2(250f, 250f); // 적중 이펙트의 화면 크기다.
    [SerializeField] private Vector2 _impactOffset; // 몬스터 기준 적중 이펙트의 위치다.
    [SerializeField, Min(0f)] private float _impactDelay; // 시전부터 실제 적중과 후속 연출까지의 게임 시간(초)이다.
    [SerializeField, Min(0.1f)] private float _impactSpeed = 1f; // 적중 이펙트 애니메이션의 재생 속도다.

    public SkillAnchor Anchor => _anchor;
    public AnimationClip RearClip => _rearClip;
    public Vector2 RearSize => _rearSize;
    public float ShakeScale => _shakeScale;
    public Vector2 EffectSize => _effectSize;
    public Vector2 EffectOffset => _effectOffset;
    public float EffectSpeed => _effectSpeed;
    public AnimationClip ImpactClip => _impactClip;
    public Vector2 ImpactSize => _impactSize;
    public Vector2 ImpactOffset => _impactOffset;
    public float ImpactDelay => _impactDelay;
    public float ImpactSpeed => _impactSpeed;

    /// <summary>스킬 계열에 맞는 능력치와 현재 레벨의 계수로 한 타의 피해를 계산한다.</summary>
    protected static BigDouble CalculateHitDamage(SkillRuntime skill)
    {
        BigDouble multiplier = skill.Config.CalculateDamageMultiplier(skill.Data.skillLevel);
        BigDouble power = skill.Config.Category == SkillCategory.Spirit
            ? StatManager.Instance.Spirit.Attack.CurrentValue
            : StatManager.Instance.Player.Ability.CurrentValue;
        return DamageCalculator.CalculateSkillDamage(multiplier, power, ArtifactManager.Instance.EffectSummary.SkillDamageBonus);
    }

    public abstract void Execute(SkillRuntime skill);
}

using BreakInfinity;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/Execution")]
public sealed class Execution : SkillEffect
{
    [SerializeField, Range(0f, 1f)] private float _healthThreshold = 0.3f; // 추가 피해가 적용되는 최대 잔여 체력 비율이다.
    [SerializeField, Min(1f)] private float _damageMultiplier = 3f; // 체력 조건을 충족했을 때의 피해 배율이다.

    public float HealthThreshold => _healthThreshold;
    public float DamageMultiplier => _damageMultiplier;

    /// <summary>타격 전 체력이 기준 이하이면 용사 스킬 피해를 증폭하고 처형 타격에 맞춰 진동한다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        Monster target = StageManager.Instance.CurrentMonster;
        BigDouble damage = CalculateHitDamage(skill);
        if (target.CurrentMonsterHP <= target.currentMonsterData.MaxHealth * _healthThreshold)
        {
            damage *= _damageMultiplier;
        }

        HapticManager.Instance?.Vibrate(32, 185);
        target.ApplyDamage(DamageRequest.CreateSkill(damage));
    }
}

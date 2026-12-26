using UnityEngine;

[CreateAssetMenu(menuName = "Skill/Effects/Damage/TimeSlash")]
public sealed class TimeSlash : SkillEffect
{
    [SerializeField, Min(0f)] private float _reductionSeconds = 2f; // 다른 장착 스킬의 남은 대기 시간에서 차감할 초다.
    public float ReductionSeconds => _reductionSeconds;

    /// <summary>참격 진동과 함께 용사 스킬 직격을 전달하고 다른 장착 스킬의 재사용 대기 시간을 단축한다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        HapticManager.Instance?.Vibrate(22, 115);
        StageManager.Instance.CurrentMonster.ApplyDamage(DamageRequest.CreateSkill(CalculateHitDamage(skill)));

        foreach (SkillExecutor slot in SkillLoadout.Instance.SkillExecutors)
        {
            SkillRuntime equipped = slot != null ? slot.Skill : null;
            if (equipped == null || equipped.Config == null || equipped.Config.skillID == skill.Config.skillID)
            {
                continue;
            }

            equipped.ReduceCoolTime(_reductionSeconds);
        }
    }
}

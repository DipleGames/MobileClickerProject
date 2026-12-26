using BreakInfinity;
using UnityEngine;

public enum CurseKind
{
    Poison,
    Bleed,
    Mark,
    Shock,
    Freeze,
    Death
}

[CreateAssetMenu(menuName = "Skill/Effects/Curse")]
public sealed class CurseEffect : SkillEffect
{
    [SerializeField] private CurseKind _kind; // 현재 적에게 부여할 저주다.
    [SerializeField, Min(1)] private int _seconds = 5; // 지속 시간과 초당 피해의 횟수다.

    [SerializeField] private AnimationClip _invocationClip; // 죽음의 저주를 걸 때 사신이 손을 드는 후경이다.
    [SerializeField] private AnimationClip _triggerClip; // 낙인 폭발이나 다음 적에게 죽음의 저주 피해가 전달될 때 재생할 클립이다.

    public AnimationClip InvocationClip => _invocationClip;
    public AnimationClip TriggerClip => _triggerClip;
    public CurseKind Kind => _kind;
    public int Seconds => _seconds;

    /// <summary>저주를 부여하고 빙결은 저주 출처의 직격으로 전달한다.</summary>
    public override void Execute(SkillRuntime skill)
    {
        Monster target = StageManager.Instance.CurrentMonster;
        BigDouble damage = CalculateHitDamage(skill);
        target.ApplyCurse(this, damage);
        HapticManager.Instance?.Vibrate(18, 90);
        if (_kind == CurseKind.Freeze)
        {
            target.ApplyDamage(DamageRequest.CreateSkill(damage, DamageSource.Curse));
        }
    }
}

using System;
using UnityEngine;

[Serializable]
public class SkillRuntime
{
    [SerializeField] private SkillConfig _config;
    [SerializeField] private SkillData _data;
    private float? _suspendedCooldown; // 별도 전투 중에는 원래 전투의 남은 시간을 초 단위로 보관한다.
    public SkillConfig Config => _config;
    public SkillData Data => _data;

    public float RemainingCoolTime { get; private set; }

    public SkillRuntime(SkillConfig config, SkillData data)
    {
        _config = config;
        _data = data;
    }

    /// <summary>
    /// 습득했고 재사용 대기 시간이 끝난 스킬인지 확인한다.
    /// </summary>
    public bool CanUse()
    {
        return Data.isUnlocked && RemainingCoolTime <= 0f;
    }

    /// <summary>
    /// 사용 가능한 스킬에 지정한 배율의 쿨타임을 시작하고 성공 여부를 반환한다.
    /// </summary>
    public bool TryUse(float cooldownMultiplier = 1f)
    {
        if (!CanUse())
        {
            return false;
        }

        RemainingCoolTime = Config.skillCoolTime * cooldownMultiplier;
        return true;
    }

    /// <summary>기존 남은 시간을 한 번만 보관하고 별도 전투에서는 바로 사용할 수 있게 한다.</summary>
    internal void SuspendCooldown()
    {
        if (_suspendedCooldown.HasValue)
        {
            return;
        }

        _suspendedCooldown = RemainingCoolTime;
        RemainingCoolTime = 0f;
    }

    /// <summary>별도 전투에서 사용한 쿨타임을 버리고 보관한 시점의 남은 시간을 복원한다.</summary>
    internal void ResumeCooldown()
    {
        if (!_suspendedCooldown.HasValue)
        {
            return;
        }

        RemainingCoolTime = _suspendedCooldown.Value;
        _suspendedCooldown = null;
    }

    /// <summary>프레임 경과 시간만큼 재사용 대기 시간을 줄인다.</summary>
    public void Tick(float deltaTime)
    {
        ReduceCoolTime(deltaTime);
    }

    /// <summary>남은 재사용 대기 시간을 지정한 초만큼 줄이고 최소 0초로 제한한다.</summary>
    public void ReduceCoolTime(float seconds)
    {
        if (RemainingCoolTime > 0f && seconds > 0f)
        {
            RemainingCoolTime = Math.Max(0f, RemainingCoolTime - seconds);
        }
    }
}

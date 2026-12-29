using System;
using UnityEngine;

[Serializable]
public class SkillRuntime
{
    [SerializeField] private SkillConfig _config;
    [SerializeField] private SkillData _data;
    private (float Remaining, float Duration)? _suspendedCooldown; // 던전 진입 전 남은 시간과 시전 당시 전체 시간을 함께 보관한다.
    public SkillConfig Config => _config;
    public SkillData Data => _data;

    public float CooldownDuration { get; private set; } // 마지막 시전 시 확정한 재사용 시간으로 슬롯 게이지의 기준이다.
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

    /// <summary>시전과 상세 정보에 같은 재사용 시간 배율을 적용한다.</summary>
    internal float CalculateCooldown(float multiplier)
    {
        return Config.skillCoolTime * multiplier;
    }

    /// <summary>시전에 성공한 시점의 재사용 시간을 기록하고 남은 시간을 초기화한다.</summary>
    public bool TryUse(float cooldownMultiplier = 1f)
    {
        if (!CanUse())
        {
            return false;
        }

        CooldownDuration = CalculateCooldown(cooldownMultiplier);
        RemainingCoolTime = CooldownDuration;
        return true;
    }

    /// <summary>남은 시간과 게이지 기준을 한 번만 보관하고 별도 전투에서는 바로 사용할 수 있게 한다.</summary>
    internal void SuspendCooldown()
    {
        if (_suspendedCooldown.HasValue)
        {
            return;
        }

        _suspendedCooldown = (RemainingCoolTime, CooldownDuration);
        CooldownDuration = 0f;
        RemainingCoolTime = 0f;
    }

    /// <summary>별도 전투에서 사용한 쿨타임을 버리고 보관한 남은 시간과 게이지 기준을 복원한다.</summary>
    internal void ResumeCooldown()
    {
        if (!_suspendedCooldown.HasValue)
        {
            return;
        }

        (RemainingCoolTime, CooldownDuration) = _suspendedCooldown.Value;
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

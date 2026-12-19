using System;
using UnityEngine;

[Serializable]
public class SkillRuntime
{
    [SerializeField] private SkillConfig _config;
    [SerializeField] private SkillData _data;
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

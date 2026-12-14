using System;
using UnityEngine;

public class ArtifactProgressTracker : SingleTon<ArtifactProgressTracker>
{
    private ArtifactProgressData _data = new(); // 유물 해금 조건에 사용하는 누적 진행도다.

    public event Action<ArtifactConditionType> OnProgressChanged; // 진행도가 변경된 조건 종류를 알린다.

    public bool IsInitialized { get; private set; }

    /// <summary>
    /// 저장된 누적 진행도를 복원한다.
    /// </summary>
    public void Initialize(ArtifactProgressData data)
    {
        if (data != null)
        {
            _data = data;
        }
        else
        {
            _data = new ArtifactProgressData();
        }

        IsInitialized = true;
    }

    /// <summary>
    /// 터치 횟수를 증가시키고 조건 진행도 변경을 알린다.
    /// </summary>
    public void AddTapCount()
    {
        if (!IsInitialized) return;

        _data.totalTapCount++;

        OnProgressChanged?.Invoke(ArtifactConditionType.TapCount);
    }

    /// <summary>
    /// 보스 처치 횟수를 증가시키고 조건 진행도 변경을 알린다.
    /// </summary>
    public void AddBossKillCount()
    {
        if (!IsInitialized) return;

        _data.totalBossKillCount++;

        OnProgressChanged?.Invoke(ArtifactConditionType.BossKillCount);
    }

    /// <summary>
    /// 광고 시청 횟수를 증가시키고 조건 변경과 저장을 알린다.
    /// </summary>
    public void AddAdWatchCount()
    {
        if (!IsInitialized) return;

        _data.totalAdWatchCount++;

        OnProgressChanged?.Invoke(ArtifactConditionType.AdWatchCount);

        SaveDataChanges.Notify();
    }

    /// <summary>
    /// 스킬 사용 횟수를 증가시키고 조건 진행도 변경을 알린다.
    /// </summary>
    public void AddSkillUseCount()
    {
        if (!IsInitialized) return;

        _data.totalSkillUseCount++;

        OnProgressChanged?.Invoke(ArtifactConditionType.SkillUseCount);
    }

    /// <summary>
    /// 더 높은 스테이지에 도달했을 때 최고 기록을 갱신하고 조건 변경을 알린다.
    /// </summary>
    public void UpdateHighestStage(int stage)
    {
        if (!IsInitialized) return;
        if (stage <= _data.highestStage) return;

        _data.highestStage = stage;

        OnProgressChanged?.Invoke(ArtifactConditionType.HighestStage);
    }

    /// <summary>
    /// 조건 종류에 해당하는 현재 진행도를 반환한다.
    /// </summary>
    public double GetProgress(ArtifactConditionType type)
    {
        return type switch
        {
            ArtifactConditionType.TapCount => _data.totalTapCount,
            ArtifactConditionType.BossKillCount => _data.totalBossKillCount,
            ArtifactConditionType.AdWatchCount => _data.totalAdWatchCount,
            ArtifactConditionType.SkillUseCount => _data.totalSkillUseCount,
            ArtifactConditionType.HighestStage => _data.highestStage,
            _ => 0
        };
    }

    /// <summary>
    /// 현재 누적 진행도를 저장용 데이터로 복제한다.
    /// </summary>
    public ArtifactProgressData GetSaveData()
    {
        return new ArtifactProgressData
        {
            totalTapCount = _data.totalTapCount,
            totalBossKillCount = _data.totalBossKillCount,
            totalAdWatchCount = _data.totalAdWatchCount,
            totalSkillUseCount = _data.totalSkillUseCount,
            highestStage = _data.highestStage
        };
    }
}

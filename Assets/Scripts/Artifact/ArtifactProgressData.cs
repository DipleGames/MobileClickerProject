using UnityEngine;
using System;

[Serializable]
public class ArtifactProgressData
{
    public long totalTapCount;
    public int totalBossKillCount;
    public int totalAdWatchCount;
    public int totalSkillUseCount;
    public int highestStage;

    /// <summary>전투 중 누적 기록과 로비 저장본의 유물 조건을 같은 기준으로 조회한다.</summary>
    public double GetProgress(ArtifactConditionType type)
    {
        return type switch
        {
            ArtifactConditionType.TapCount => totalTapCount,
            ArtifactConditionType.BossKillCount => totalBossKillCount,
            ArtifactConditionType.AdWatchCount => totalAdWatchCount,
            ArtifactConditionType.SkillUseCount => totalSkillUseCount,
            ArtifactConditionType.HighestStage => highestStage,
            _ => 0
        };
    }
}

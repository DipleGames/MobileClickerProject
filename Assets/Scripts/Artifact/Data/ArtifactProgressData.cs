using System;
using System.Collections.Generic;

[Serializable]
public struct ArtifactCounter
{
    public int artifactId; // 도감 순서와 무관한 고정 유물 ID다.
    public int count; // 조합이 실제로 성립한 누적 횟수다.
}

[Serializable]
public class ArtifactProgressData
{
    public long totalTapCount;
    public int totalBossKillCount;
    public int totalAdWatchCount;
    public int totalSkillUseCount;
    public int highestStage;
    public int highestRefinement; // 정산된 자동 재련 묶음의 중간 단계까지 포함한 최고 기록이다.
    public int totalEssence; // 정수 광산에서 지급과 저장이 모두 성공한 수량이다.
    public int totalGoldDrops; // 골드 액수와 무관한 드롭 성공 횟수다.
    public List<ArtifactCounter> counters = new(); // 공용 합계로 판정할 수 없는 유물별 기록이다.

    /// <summary>저장 후보의 진행 변경이 실제 전투에 미리 반영되지 않도록 목록을 복제한다.</summary>
    public ArtifactProgressData Copy()
    {
        var copy = (ArtifactProgressData)MemberwiseClone();
        copy.counters = new List<ArtifactCounter>(counters);
        return copy;
    }

    /// <summary>현재 단계와 저장 기록을 함께 사용해 로비와 전투의 해금 기준을 통일한다.</summary>
    internal bool IsEligible(ArtifactConfig config, int stage, int refinement, int grade)
    {
        ArtifactUnlockCondition condition = config.condition;
        if (condition == null || condition.requiredValue < 1)
        {
            return false;
        }
        long progress = condition.conditionType switch
        {
            ArtifactConditionType.TapCount => totalTapCount,
            ArtifactConditionType.BossKillCount => totalBossKillCount,
            ArtifactConditionType.AdWatchCount => totalAdWatchCount,
            ArtifactConditionType.SkillUseCount => totalSkillUseCount,
            ArtifactConditionType.HighestStage => Math.Max(stage, highestStage),
            ArtifactConditionType.RefinementLevel => Math.Max(refinement, highestRefinement),
            ArtifactConditionType.AwakeningGrade => grade,
            ArtifactConditionType.EssenceReceived => totalEssence,
            ArtifactConditionType.GoldDropped => totalGoldDrops,
            _ => GetCounter(config.artifactId)
        };
        return progress >= condition.requiredValue;
    }

    /// <summary>복원 시에만 필요한 개별 누적 기록을 찾는다.</summary>
    private int GetCounter(int id)
    {
        foreach (ArtifactCounter counter in counters)
        {
            if (counter.artifactId == id)
            {
                return counter.count;
            }
        }
        return 0;
    }
}

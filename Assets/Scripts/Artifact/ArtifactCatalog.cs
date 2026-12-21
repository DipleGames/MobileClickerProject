using System.Collections.Generic;
using UnityEngine;

/// <summary>전투와 로비에서 같은 유물 목록을 저장된 ID에 연결한다.</summary>
public sealed class ArtifactCatalog : ScriptableObject
{
    [System.Serializable]
    private sealed class ArtifactList
    {
        public List<ArtifactConfig> artifacts = new(); // 조건별로 묶은 유물 설정이다.
    }

    [SerializeField] private List<ArtifactList> _artifactConfigs = new(); // 전투의 조건별 유물 순서를 유지한다.

    /// <summary>저장에 없는 유물은 잠긴 상태로 준비하고 중복 ID는 첫 번째 설정만 사용한다.</summary>
    internal IEnumerable<ArtifactRuntime> RestoreArtifacts(List<ArtifactData> saved)
    {
        Dictionary<int, ArtifactData> byId = new();
        if (saved != null)
        {
            foreach (ArtifactData data in saved)
            {
                if (data != null)
                {
                    byId[data.artifactId] = data;
                }
            }
        }

        HashSet<int> registered = new();
        foreach (ArtifactList group in _artifactConfigs)
        {
            foreach (ArtifactConfig config in group.artifacts)
            {
                if (config == null || !registered.Add(config.artifactId))
                {
                    continue;
                }
                byId.TryGetValue(config.artifactId, out ArtifactData data);
                yield return new ArtifactRuntime(config, data ?? new ArtifactData(config.artifactId));
            }
        }
    }

    /// <summary>저장본을 바꾸지 않고 전투 진입 시 조건이 충족될 유물까지 반영한다.</summary>
    internal ArtifactEffectSummary CalculateEffects(SaveData data)
    {
        ArtifactProgressData progress = data.artifactProgressData ?? new ArtifactProgressData();
        return ArtifactEffectSummary.Calculate(GetActiveArtifacts(data, progress));
    }

    /// <summary>이미 열린 유물과 이번 스테이지 진입으로 해금되는 유물의 효과를 읽는다.</summary>
    private IEnumerable<ArtifactRuntime> GetActiveArtifacts(SaveData data, ArtifactProgressData progress)
    {
        foreach (ArtifactRuntime artifact in RestoreArtifacts(data.artifactDatas))
        {
            if (artifact.IsUnlocked)
            {
                yield return artifact;
                continue;
            }
            ArtifactUnlockCondition condition = artifact.Config.condition;
            if (condition == null)
            {
                continue;
            }
            double value = condition.conditionType == ArtifactConditionType.HighestStage
                ? Mathf.Max(1, data.GetHighestReachedStage())
                : progress.GetProgress(condition.conditionType);
            if (value >= condition.requiredValue)
            {
                yield return new ArtifactRuntime(artifact.Config, new ArtifactData(artifact.Id) { isUnlocked = true });
            }
        }
    }
}

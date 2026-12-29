using System.Collections.Generic;
using UnityEngine;

/// <summary>전투와 로비에서 같은 유물 목록을 저장된 ID에 연결한다.</summary>
public sealed class ArtifactCatalog : ScriptableObject
{
#if UNITY_EDITOR
    [SerializeField, HideInInspector] private int _lastIssuedId = 10000; // 삭제한 번호를 다시 발급하지 않도록 마지막 발급 번호를 보존한다.
    public int LastIssuedId => _lastIssuedId;
#endif
    [SerializeField] private List<ArtifactConfig> _artifacts = new(); // 목록 순서가 도감 순서이며 저장은 개별 설정의 고정 ID를 사용한다.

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
        foreach (ArtifactConfig config in _artifacts)
        {
            if (config == null || !registered.Add(config.artifactId))
            {
                continue;
            }
            byId.TryGetValue(config.artifactId, out ArtifactData data);
            yield return new ArtifactRuntime(config, data ?? new ArtifactData(config.artifactId));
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
            if (progress.IsEligible(artifact.Config, Mathf.Max(1, data.GetHighestReachedStage()),
                data.refinementLevel, data.spiritAwakening.grade))
            {
                yield return new ArtifactRuntime(artifact.Config, new ArtifactData(artifact.Id) { isUnlocked = true });
            }
        }
    }
}

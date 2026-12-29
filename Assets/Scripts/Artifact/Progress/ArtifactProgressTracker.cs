using System;
using System.Collections.Generic;

public class ArtifactProgressTracker : SingleTon<ArtifactProgressTracker>
{
    private ArtifactProgressData _data = new(); // 유물 해금 조건에 사용하는 누적 진행도다.
    private readonly Dictionary<int, int> _indices = new(); // 유물 ID별 카운터의 목록 위치다.
    private IArtifactCollector[] _collectors; // 프로필 재초기화 시 중복 구독을 막고 씬 종료 시 해제한다.
    private RefinementManager _refinement; // 결제가 확정된 묶음의 최고 단계를 전달한다.
    private SpiritAwakeningManager _awakening; // 현재 계정의 각성 단계를 제공한다.

    internal event Action<ArtifactEvent> OnProgressChanged; // 변경된 조건 종류와 행동 정보를 알린다.

    public bool IsInitialized { get; private set; }
    public int HighestStage => _data.highestStage;

    /// <summary>현재 프로필의 기록과 색인을 복원하고 첫 전투 전에 이벤트를 한 번만 연결한다.</summary>
    public void Initialize(SaveData profile)
    {
        _data = profile.artifactProgressData?.Copy() ?? new ArtifactProgressData();
        _data.highestStage = Math.Max(1, profile.GetHighestReachedStage());
        _data.highestRefinement = Math.Max(profile.refinementLevel, _data.highestRefinement);
        _indices.Clear();
        for (int i = 0; i < _data.counters.Count; i++)
        {
            _indices.Add(_data.counters[i].artifactId, i);
        }
        if (IsInitialized)
        {
            return;
        }

        _refinement = RefinementManager.Instance;
        _awakening = GameManager.Instance.Awakening;
        _collectors = new IArtifactCollector[]
        {
            new CombatCollector(),
            new SkillCollector(),
            new GrowthCollector(),
            new RewardCollector()
        };
        foreach (IArtifactCollector collector in _collectors)
        {
            collector.Subscribe(RecordProgress);
        }
        IsInitialized = true;
    }

    /// <summary>씬을 떠날 때 터치, 전투, 성장과 보상 이벤트 구독을 해제한다.</summary>
    protected override void OnDestroy()
    {
        if (_collectors != null)
        {
            foreach (IArtifactCollector collector in _collectors)
            {
                collector.Unsubscribe();
            }
        }
        base.OnDestroy();
    }

    /// <summary>공통 기록을 먼저 갱신하고 해당 조건을 구독하는 유물에만 행동을 전달한다.</summary>
    private void RecordProgress(ArtifactEvent action)
    {
        switch (action.Type)
        {
            case ArtifactConditionType.TapCount:
                _data.totalTapCount++;
                break;
            case ArtifactConditionType.BossKillCount:
                _data.totalBossKillCount++;
                break;
            case ArtifactConditionType.AdWatchCount:
                _data.totalAdWatchCount++;
                break;
            case ArtifactConditionType.SkillUseCount:
                _data.totalSkillUseCount++;
                break;
            case ArtifactConditionType.GoldDropped:
                _data.totalGoldDrops++;
                break;
            case ArtifactConditionType.HighestStage:
                if (action.Value <= _data.highestStage)
                {
                    return;
                }
                _data.highestStage = action.Value;
                break;
            case ArtifactConditionType.RefinementLevel:
                if (action.Value <= _data.highestRefinement)
                {
                    return;
                }
                _data.highestRefinement = action.Value;
                break;
        }
        OnProgressChanged?.Invoke(action);
        if (action.Type == ArtifactConditionType.AdWatchCount)
        {
            SaveDataChanges.Notify();
        }
    }

    /// <summary>광산 보상과 함께 저장된 누적 정수 수량을 반영한다.</summary>
    internal void ApplyEssenceTotal(int total)
    {
        _data.totalEssence = total;
        OnProgressChanged?.Invoke(new ArtifactEvent(ArtifactConditionType.EssenceReceived));
    }

    /// <summary>실제 행동이 필터를 통과한 경우만 개별 기록을 하나 올리고 달성 여부를 반환한다.</summary>
    internal bool TryAdvance(ArtifactConfig config, in ArtifactEvent action)
    {
        if (!config.condition.UsesCounter)
        {
            return IsEligible(config);
        }
        if (!ArtifactConditionEvaluator.Matches(config.condition, action))
        {
            return false;
        }
        if (!_indices.TryGetValue(config.artifactId, out int index))
        {
            index = _data.counters.Count;
            _indices.Add(config.artifactId, index);
            _data.counters.Add(new ArtifactCounter { artifactId = config.artifactId });
        }
        ArtifactCounter counter = _data.counters[index];
        counter.count++;
        _data.counters[index] = counter;
        return counter.count >= config.condition.requiredValue;
    }

    /// <summary>복원한 누적 기록과 이미 적용된 성장 단계로 달성 여부를 확인한다.</summary>
    internal bool IsEligible(ArtifactConfig config)
    {
        return _data.IsEligible(config, HighestStage, _refinement.CurrentLevel, _awakening.CurrentGrade);
    }

    /// <summary>현재 누적 진행도를 저장용 데이터로 복제한다.</summary>
    public ArtifactProgressData GetSaveData()
    {
        return _data.Copy();
    }
}

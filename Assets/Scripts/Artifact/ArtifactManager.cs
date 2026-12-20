using System;
using System.Collections.Generic;
using UnityEngine;

public class ArtifactManager : SingleTon<ArtifactManager>
{
    [System.Serializable]
    public class ArtifactList
    {
        public List<ArtifactConfig> artifacts = new();
    }


    [SerializeField] private List<ArtifactList> _artifactConfigs = new();
    [SerializeField] private int _testArtifactId;

    private readonly Dictionary<int, ArtifactRuntime> _artifacts = new();
    private readonly Dictionary<ArtifactConditionType, List<ArtifactRuntime>> _conditionMap = new();

    private ArtifactProgressTracker _progressTracker;

    public event Action OnArtifactsInitialized;
    public event Action OnArtifactChanged;
    public event Action<int> OnArtifactUnlocked;

    public IReadOnlyDictionary<int, ArtifactRuntime> Artifacts => _artifacts;
    public ArtifactEffectSummary EffectSummary { get; private set; } = new();

    protected override void Awake()
    {
        base.Awake();
    }

    /// <summary>유물 진행도 구독과 싱글톤 참조를 해제한다.</summary>
    protected override void OnDestroy()
    {
        if (_progressTracker != null)
        {
            _progressTracker.OnProgressChanged -= CheckUnlockConditions;
        }
        base.OnDestroy();
    }

    /// <summary>
    /// 설정과 저장 데이터로 유물을 복원하고 영구 효과와 화면을 초기화한다.
    /// </summary>
    public void InitializeArtifacts(List<ArtifactData> savedDatas)
    {
        _artifacts.Clear();
        _conditionMap.Clear();

        Dictionary<int, ArtifactData> savedDict = new();

        if (savedDatas != null)
        {
            foreach (var data in savedDatas)
            {
                if (data != null)
                {
                    savedDict[data.artifactId] = data;
                }
            }
        }

        for(int i=0; i<_artifactConfigs.Count; i++)
        {
            ArtifactList artifactConfigs = _artifactConfigs[i];
            foreach (var config in artifactConfigs.artifacts)
            {
                if (config == null)
                {
                    continue;
                }

                if (_artifacts.ContainsKey(config.artifactId))
                {
                    continue;
                }

                if (!savedDict.TryGetValue(config.artifactId, out var data))
                {
                    data = new ArtifactData(config.artifactId);
                }

                var runtime = new ArtifactRuntime(config, data);

                _artifacts.Add(config.artifactId, runtime);

                RegisterCondition(runtime);
            }
        }

        BindProgressTracker();

        CheckAllUnlockConditions();

        RecalculateEffects();

        OnArtifactsInitialized?.Invoke();
        OnArtifactChanged?.Invoke();
    }

    /// <summary>
    /// 진행도 변경 이벤트를 구독한다.
    /// </summary>
    private void BindProgressTracker()
    {
        if (_progressTracker != null)
            _progressTracker.OnProgressChanged -= CheckUnlockConditions;

        _progressTracker = ArtifactProgressTracker.Instance;

        _progressTracker.OnProgressChanged += CheckUnlockConditions;
    }

    /// <summary>
    /// 유물을 해금 조건 종류에 따라 분류한다.
    /// </summary>
    private void RegisterCondition(ArtifactRuntime artifact)
    {
        if (artifact.Config.condition == null) return;

        var type = artifact.Config.condition.conditionType;

        if (!_conditionMap.TryGetValue(type, out var list))
        {
            list = new List<ArtifactRuntime>();
            _conditionMap.Add(type, list);
        }

        list.Add(artifact);
    }

    /// <summary>
    /// 초기화 시 모든 해금 조건을 검사한다.
    /// </summary>
    private void CheckAllUnlockConditions()
    {
        foreach (var type in _conditionMap.Keys)
        {
            CheckUnlockConditions(type);
        }
    }

    /// <summary>
    /// 변경된 조건에 해당하는 유물만 검사한다.
    /// </summary>
    private void CheckUnlockConditions(ArtifactConditionType type)
    {
        if (!_conditionMap.TryGetValue(type, out var artifacts))
            return;

        double progress = _progressTracker.GetProgress(type);

        foreach (var artifact in artifacts)
        {
            if (artifact.IsUnlocked) continue;

            if (progress >= artifact.Config.condition.requiredValue)
            {
                TryUnlockArtifact(artifact.Id);
            }
        }
    }

    /// <summary>
    /// 유물을 해금하고 변경 상태를 알린다.
    /// </summary>
    public bool TryUnlockArtifact(int artifactId)
    {
        if (!_artifacts.TryGetValue(artifactId, out var artifact))
        {
            return false;
        }

        if (!artifact.Unlock())
        {
            return false;
        }

        RecalculateEffects();

        SaveDataChanges.Notify();

        OnArtifactChanged?.Invoke();
        OnArtifactUnlocked?.Invoke(artifactId);

        return true;
    }

    /// <summary>
    /// 해금된 유물을 수령한다.
    /// </summary>
    public bool TryClaimArtifact(int artifactId)
    {
        if (!_artifacts.TryGetValue(artifactId, out var artifact))
        {
            return false;
        }

        if (!artifact.Claim())
        {
            return false;
        }

        SaveDataChanges.Notify();

        OnArtifactChanged?.Invoke();

        return true;
    }

    /// <summary>
    /// 지정한 ID의 유물을 반환한다.
    /// </summary>
    public ArtifactRuntime GetArtifact(int artifactId)
    {
        return _artifacts.TryGetValue(artifactId, out var artifact)
            ? artifact : null;
    }

    /// <summary>
    /// 유물 해금 조건의 현재 진행도를 반환한다.
    /// </summary>
    public double GetArtifactProgress(int artifactId)
    {
        var artifact = GetArtifact(artifactId);

        if (artifact == null || artifact.Config.condition == null)
            return 0;

        return _progressTracker.GetProgress(artifact.Config.condition.conditionType);
    }

    /// <summary>
    /// 미리 합산한 추가 효과를 반환한다. 0.1은 10% 증가 또는 감소를 뜻한다.
    /// </summary>
    public double GetEffectBonus(ArtifactEffectType type)
    {
        return EffectSummary.GetBonus(type);
    }

    /// <summary>
    /// 해금된 유물의 효과를 합산해 공격력·골드 배율과 용사의 치명타 보너스를 갱신한다.
    /// </summary>
    private void RecalculateEffects()
    {
        Dictionary<ArtifactEffectType, double> bonuses = new();
        foreach (ArtifactRuntime artifact in _artifacts.Values)
        {
            if (!artifact.IsUnlocked || artifact.Config.effects == null)
            {
                continue;
            }

            foreach (ArtifactEffect effect in artifact.Config.effects)
            {
                if (effect == null)
                {
                    continue;
                }

                bonuses.TryGetValue(effect.effectType, out double previousBonus);
                double bonus = previousBonus + effect.value;
                if (!Enum.IsDefined(typeof(ArtifactEffectType), effect.effectType) || effect.value < 0d || double.IsNaN(bonus) || double.IsInfinity(bonus))
                {
                    Debug.LogWarning($"유물 {artifact.Id}의 유효하지 않은 효과를 제외합니다: {effect.effectType}, {effect.value}");
                    continue;
                }

                bonuses[effect.effectType] = bonus;
            }
        }

        EffectSummary = new ArtifactEffectSummary(bonuses);
        StatManager stats = StatManager.Instance;
        stats.Player.Attack.SetArtifactMultiplier(1d + EffectSummary.AttackPowerBonus);
        stats.Spirit.Attack.SetArtifactMultiplier(1d + EffectSummary.SpiritDamageBonus);
        DropManager.Instance?.SetArtifactGoldMultiplier(1d + EffectSummary.GoldGainBonus);
        stats.Player.CriticalChance.SetArtifactBonus(EffectSummary.CriticalChanceBonus);
        stats.Player.CriticalDamage.SetArtifactBonus(EffectSummary.CriticalValueBonus);
    }

    /// <summary>
    /// 유물의 현재 상태를 저장용 데이터로 복제한다.
    /// </summary>
    public List<ArtifactData> GetArtifactSaveData()
    {
        List<ArtifactData> result = new();

        foreach (var artifact in _artifacts.Values)
        {
            result.Add(new ArtifactData(artifact.Id)
            {
                isUnlocked = artifact.IsUnlocked,
                isClaimed = artifact.IsClaimed
            });
        }

        return result;
    }

    #region 테스트

    [ContextMenu("Test/Unlock Artifact")]
    private void TestUnlockArtifact()
    {
        if (!Application.isPlaying) return;

        bool success = TryUnlockArtifact(_testArtifactId);

        Debug.Log($"유물 {_testArtifactId} 해금 결과: {success}");
    }

    /// <summary>
    /// 테스트 유물을 잠그고 해당 유물의 영구 효과를 제거한다.
    /// </summary>
    [ContextMenu("Test/Lock Artifact")]
    private void TestLockArtifact()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (!_artifacts.TryGetValue(_testArtifactId, out var artifact))
        {
            return;
        }

        artifact.Data.isUnlocked = false;
        artifact.Data.isClaimed = false;

        RecalculateEffects();

        OnArtifactChanged?.Invoke();
        SaveDataChanges.Notify();

        Debug.Log($"유물 {_testArtifactId}을 다시 잠갔습니다.");
    }

    #endregion
}

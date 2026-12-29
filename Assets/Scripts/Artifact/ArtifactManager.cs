using System;
using System.Collections.Generic;
using UnityEngine;

public class ArtifactManager : SingleTon<ArtifactManager>
{
    [SerializeField] private ArtifactCatalog _catalog; // 로비와 전투가 함께 참조하는 유물 목록이다.
    [SerializeField] private int _testArtifactId;

    private readonly Dictionary<int, ArtifactRuntime> _artifacts = new();
    private readonly Dictionary<ArtifactConditionType, List<ArtifactRuntime>> _conditionMap = new(); // 미획득 유물만 행동별로 분류한다.

    private readonly List<int> _newUnlocks = new(); // 이번 진행도 변경으로 발견한 유물을 알림 순서대로 모은다.
    private ArtifactProgressTracker _progressTracker;

    public event Action OnArtifactsInitialized;
    public event Action OnArtifactChanged;
    public event Action<int> OnArtifactUnlocked;

    public IReadOnlyDictionary<int, ArtifactRuntime> Artifacts => _artifacts;
    public ArtifactEffectSummary EffectSummary { get; private set; } = new();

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
    /// 카탈로그에 등록된 유물을 복원하고 해금 조건을 검사한 뒤 영구 효과와 도감을 한 번 초기화한다.
    /// </summary>
    public void InitializeArtifacts(List<ArtifactData> savedDatas)
    {
        _artifacts.Clear();
        _conditionMap.Clear();
        _newUnlocks.Clear();
        BindProgressTracker();

        foreach (ArtifactRuntime runtime in _catalog.RestoreArtifacts(savedDatas))
        {
            _artifacts.Add(runtime.Id, runtime);
            // 초기화 시 모든 해금 조건을 검사한다.
            if (!runtime.IsUnlocked && _progressTracker.IsEligible(runtime.Config) && runtime.Unlock())
            {
                _newUnlocks.Add(runtime.Id);
            }
            RegisterCondition(runtime);
        }

        ApplyUnlocks(initializing: true);
    }

    /// <summary>
    /// 진행도 변경 이벤트를 구독한다.
    /// </summary>
    private void BindProgressTracker()
    {
        if (_progressTracker != null)
        {
            _progressTracker.OnProgressChanged -= CheckUnlockConditions;
        }

        _progressTracker = ArtifactProgressTracker.Instance;

        _progressTracker.OnProgressChanged += CheckUnlockConditions;
    }

    /// <summary>
    /// 잠긴 유물만 조건 종류에 따라 한 번씩 등록한다.
    /// </summary>
    private void RegisterCondition(ArtifactRuntime artifact)
    {
        if (artifact.IsUnlocked || artifact.Config.condition == null)
        {
            return;
        }

        var type = artifact.Config.condition.conditionType;

        if (!_conditionMap.TryGetValue(type, out var list))
        {
            list = new List<ArtifactRuntime>();
            _conditionMap.Add(type, list);
        }

        if (!list.Contains(artifact))
        {
            list.Add(artifact);
        }
    }

    /// <summary>변경된 조건에 해당하는 유물만 검사하고 새 해금이 있으면 효과와 화면을 한 번 갱신한다.</summary>
    private void CheckUnlockConditions(ArtifactEvent action)
    {
        if (!_conditionMap.TryGetValue(action.Type, out var artifacts))
        {
            return;
        }
        for (int i = 0; i < artifacts.Count;)
        {
            ArtifactRuntime artifact = artifacts[i];
            if (_progressTracker.TryAdvance(artifact.Config, action) && artifact.Unlock())
            {
                _newUnlocks.Add(artifact.Id);
                artifacts.RemoveAt(i);
            }
            else
            {
                i++;
            }
        }
        if (_newUnlocks.Count > 0)
        {
            ApplyUnlocks();
        }
    }

    /// <summary>지정한 유물 하나를 해금하고 조건 달성과 같은 순서로 효과와 알림을 반영한다.</summary>
    public bool TryUnlockArtifact(int artifactId)
    {
        if (!_artifacts.TryGetValue(artifactId, out var artifact) || !artifact.Unlock())
        {
            return false;
        }

        if (artifact.Config.condition != null && _conditionMap.TryGetValue(artifact.Config.condition.conditionType, out var list))
        {
            list.Remove(artifact);
        }
        _newUnlocks.Add(artifactId);
        ApplyUnlocks();
        return true;
    }

    /// <summary>효과와 도감을 한 번 갱신하고 새 해금이 있을 때만 저장과 개별 발견 알림을 요청한다.</summary>
    private void ApplyUnlocks(bool initializing = false)
    {
        RecalculateEffects();
        if (_newUnlocks.Count > 0)
        {
            SaveDataChanges.Notify();
        }
        if (initializing)
        {
            OnArtifactsInitialized?.Invoke();
        }
        OnArtifactChanged?.Invoke();
        foreach (int id in _newUnlocks)
        {
            OnArtifactUnlocked?.Invoke(id);
        }
        _newUnlocks.Clear();
    }

    /// <summary>
    /// 해금된 유물의 효과를 합산해 공격력·골드 배율과 용사의 치명타 보너스를 갱신한다.
    /// </summary>
    private void RecalculateEffects()
    {
        EffectSummary = ArtifactEffectSummary.Calculate(_artifacts.Values);
        StatManager stats = StatManager.Instance;
        stats.Player.Attack.SetArtifactMultiplier(1d + EffectSummary.AttackPowerBonus);
        stats.Spirit.Attack.SetArtifactMultiplier(1d + EffectSummary.SpiritDamageBonus);
        DropManager.Instance?.SetArtifactGoldMultiplier(1d + EffectSummary.GoldGainBonus);
        stats.Player.CriticalChance.SetArtifactBonus(EffectSummary.CriticalChanceBonus);
        stats.Player.CriticalDamage.SetArtifactBonus(EffectSummary.CriticalValueBonus);
    }

    /// <summary>
    /// 카탈로그에 등록된 유물의 해금·수령 기록만 저장용 목록에 복사한다.
    /// </summary>
    public List<ArtifactData> GetArtifactSaveData()
    {
        List<ArtifactData> result = new(_artifacts.Count);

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

    /// <summary>테스트 유물을 강제로 열고 실제 해금과 같은 표시와 저장을 요청한다.</summary>
    [ContextMenu("Test/Unlock Artifact")]
    private void TestUnlockArtifact()
    {
        if (!Application.isPlaying)
        {
            return;
        }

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
        RegisterCondition(artifact);

        RecalculateEffects();

        OnArtifactChanged?.Invoke();
        SaveDataChanges.Notify();

        Debug.Log($"유물 {_testArtifactId}을 다시 잠갔습니다.");
    }

    #endregion
}

using UnityEngine;
using UnityEngine.Serialization;
using System;
using System.Collections;

public class StageManager : SingleTon<StageManager>
{
    public event Action<int> OnChangedStage;
    public event Action<int> OnHighestStageChanged; // 새 최고층에 처음 진입한 경우에만 유물 해금 조건을 알린다.
    public event Action OnLayerCleared; // 계층 보스 처치와 보상 정산이 확정된 순간을 알린다.
    public event Action OnClearedLayerCountChanged; // 저장 복원이나 계층 돌파로 개방 조건이 달라졌음을 알린다.

    [FormerlySerializedAs("stageConfig")]
    [Header("StageConfig")]
    [SerializeField] private StageConfig _stageConfig;

    [Header("필드")]
    [SerializeField] private int _currentStage = 1;
    [SerializeField] private bool _isClear = false;
    [SerializeField] private Monster _currentMonster;

    [SerializeField] private LayerBossEncounter _layer = new(); // 계층 도전의 설정과 전투 흐름을 관리한다.
    private StageDataGenerator _generator; // 일반 몬스터와 계층 보스의 전투 데이터를 생성한다.
    private StageAssetCache _assets; // 현재 전투와 다음 구간, 입구 훈련에 필요한 편성의 사용 기간을 관리한다.
    private int _rewardStage = 1; // 현재 회차에서 패배하거나 후퇴해도 보존하는 정산 최고층이다.
    private int _highestStage = 1; // 환생해도 유지하는 전체 회차의 최고 도달 층이다.
    private Coroutine _bossRoutine; // 현재 적의 보스 제한시간을 관리한다.

    public int CombatId { get; private set; } // 계층 입구를 오갈 때 이전 전투의 예약 공격을 구분한다.
    public PartyDebuffs Debuffs => _layer?.Debuffs;
    public bool IsInDungeon { get; private set; } // 일반 스테이지 진행을 보류하고 별도 전투 대상을 사용하는 동안 유지한다.
    public bool IsAtLayerGate => _layer.IsAtGate;
    /// <summary>처치 정산, 던전, 보스전과 결과 연출 중에는 환생창을 막고 계층 입구와 훈련 중에는 허용한다.</summary>
    public bool CanOpenRebirth => !_isClear && !IsInDungeon && !_layer.IsPresentingBossResult &&
        _currentMonster.currentMonsterData?.isBoss != true &&
        (_layer.IsInactive || _layer.IsAtGate || _layer.IsTraining);
    public bool IsRegularBattle => !_isClear && !IsInDungeon && _layer.IsInactive &&
        _bossRoutine == null && _currentMonster.CanTakeDamage && !_currentMonster.currentMonsterData.isBoss;
    public bool CanEnterDungeon => !IsInDungeon && !_isClear && _layer.CanLeaveForDungeon &&
        _bossRoutine == null && _currentMonster.currentMonsterData?.isBoss != true;
    public bool IsTraining => _layer.IsTraining;
    public bool IsLayerBoss => _layer?.IsBossActive == true;
    public bool IsPresentingBossResult => _layer?.IsPresentingBossResult == true;
    public int CurrentStage => _currentStage;
    public int ClearedLayerCount { get; private set; } // 최고 도달 기록과 승리 확정 시점까지 반영한 계층 돌파 수
    public int ResumeStage => IsLayerBoss && _isClear ? _currentStage + 1 : _currentStage; // 계층 승리 연출 중에도 다음 단계에서 재개한다.
    public int RewardStage => Math.Max(_rewardStage, ResumeStage); // 계층 승리 직후 저장에도 다음 층을 반영한다.
    public int HighestReachedStage => Math.Max(_highestStage, ResumeStage); // 계층 승리 연출 중에도 다음 층을 저장과 해금에 반영한다.
    public bool IsClear => _isClear;
    public Monster CurrentMonster => _currentMonster;
    public StageConfig StageConfig => _stageConfig;

    /// <summary>전투 리소스와 계층 진행을 연결하고 스테이지 이동 시 정령 대상과 최고층을 차례로 갱신한다.</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
        {
            return;
        }

        _assets = new StageAssetCache(_stageConfig, new AddressableAssetProvider());
        _generator = new StageDataGenerator(_stageConfig, _assets);
        _currentMonster.DamageResolved += HandleGoldDrop;
        _currentMonster.Defeated += HandleMonsterDied;
        _layer.Initialize(_currentMonster, _generator);
        _layer.TrainingRemovalRequested += ReturnToGate;
        _layer.RetreatRequested += HandleRetreatRequested;
        _layer.BattleStarted += StartBossTimer;
        _layer.VictoryCompleted += ChangeStage;
        OnChangedStage += Player.Instance.spirit.HandleStageChanged;
        OnChangedStage += UpdateHighestStage;
    }

    /// <summary>새 층에 진입한 시점에만 최고 기록을 갱신하고 복귀나 재도전에서는 다시 알리지 않는다.</summary>
    private void UpdateHighestStage(int stage)
    {
        if (stage <= _highestStage)
        {
            return;
        }

        _highestStage = stage;
        OnHighestStageChanged?.Invoke(stage);
    }

    /// <summary>복원한 최고 기록과 이번 계층 승리를 반영해 돌파 수가 바뀔 때만 알린다.</summary>
    private void UpdateClearedLayerCount()
    {
        int clearedLayers = StageProgression.GetClearedLayerCount(HighestReachedStage);
        if (ClearedLayerCount == clearedLayers)
        {
            return;
        }

        ClearedLayerCount = clearedLayers;
        OnClearedLayerCountChanged?.Invoke();
    }

    /// <summary>씬을 떠날 때 후퇴를 포함한 전투 구독과 편성 미리 읽기를 해제한다.</summary>
    protected override void OnDestroy()
    {
        if (_currentMonster != null)
        {
            _currentMonster.DamageResolved -= HandleGoldDrop;
            _currentMonster.Defeated -= HandleMonsterDied;
        }
        if (_layer != null)
        {
            _layer.TrainingRemovalRequested -= ReturnToGate;
            _layer.RetreatRequested -= HandleRetreatRequested;
            _layer.BattleStarted -= StartBossTimer;
            _layer.VictoryCompleted -= ChangeStage;
            _layer.Dispose();
        }
        _assets?.Release();
        base.OnDestroy();
    }

    /// <summary>용사 평타가 적중하면 현재 회차의 정산 최고층과 훈련 여부로 골드 드롭을 한 번 판정한다.</summary>
    private void HandleGoldDrop(DamageResult result)
    {
        if (!result.IsDirectHit || result.Request.Source != DamageSource.HeroBasic || IsInDungeon || IsLayerBoss)
        {
            return;
        }

        DropManager.Instance.DropGold(StatManager.Instance.Player, RewardStage, IsTraining);
    }

    /// <summary>던전 처치는 해당 전투에 맡기고, 계층 승리는 연출 전에 정산하며 일반 처치는 후속 효과를 전달한다.</summary>
    private void HandleMonsterDied(float delay, Action<Monster> nextTargetEffect)
    {
        if (IsInDungeon || _isClear)
        {
            return;
        }

        _isClear = true;
        StopBossTimer();
        if (IsLayerBoss)
        {
            EndCombat();
            DropManager.Instance.SettleGold();
            UpdateClearedLayerCount();
            OnLayerCleared?.Invoke();
            _layer.PlayVictory(delay);
            return;
        }

        if (delay > 0f)
        {
            StartCoroutine(WaitForDefeatRoutine(_currentMonster.currentMonsterData, delay, nextTargetEffect));
            return;
        }
        AdvanceAfterDefeat(nextTargetEffect);
    }

    /// <summary>피격 연출 중 대상이 바뀌면 이전 처치에 따른 이동과 후속 효과를 함께 취소한다.</summary>
    private IEnumerator WaitForDefeatRoutine(MonsterData defeated, float duration, Action<Monster> nextTargetEffect)
    {
        yield return new WaitForSeconds(duration);
        if (_isClear && _currentMonster.currentMonsterData == defeated)
        {
            AdvanceAfterDefeat(nextTargetEffect);
        }
    }

    /// <summary>기존 타격 대기가 끝난 뒤 처치 자세를 남기고 즉시 진행한다. 계층 입구에는 처치 후속 효과를 넘기지 않는다.</summary>
    private void AdvanceAfterDefeat(Action<Monster> nextTargetEffect)
    {
        _currentMonster.PlayDefeat();
        ChangeStage(_currentStage + 1);
        if (!_currentMonster.IsDie)
        {
            nextTargetEffect?.Invoke(_currentMonster);
        }
    }

    /// <summary>처치가 확정되기 전에 후퇴하면 같은 계층의 소환과 도전 선택 화면으로 돌아간다.</summary>
    private void HandleRetreatRequested()
    {
        if (_isClear)
        {
            return;
        }

        ReturnToGate();
    }

    /// <summary>샌드백 제거, 후퇴와 시간 초과 시 같은 단계에서 잔여 공격을 취소하고 골드를 한 번 정산한다.</summary>
    private void ReturnToGate()
    {
        StopBossTimer();
        EndCombat();
        _layer.ReturnToGate();
        DropManager.Instance.SettleGold();
        SaveDataChanges.Notify();
    }

    /// <summary>일반 보스와 계층 보스 모두 전투가 준비된 시점부터 제한 시간을 시작한다.</summary>
    private void StartBossTimer()
    {
        _isClear = false;
        _bossRoutine = StartCoroutine(RunBossTimerRoutine(_currentStage));
    }

    /// <summary>입장 확정 후 스테이지 쿨타임을 보관하고 남은 골드를 연출 없이 정산한 뒤 현재 단계에서 던전 대상을 연결한다.</summary>
    public bool TryEnterDungeon(MonsterData target)
    {
        if (!CanEnterDungeon || target == null || target.MaxHealth <= 0d)
        {
            return false;
        }

        IsInDungeon = true;
        EndCombat();
        SkillManager.Instance.BeginDungeonCooldowns();
        _layer.Close();
        DropManager.Instance.SettleGold(GoldSettlementMode.Silent);
        _currentMonster.InitializeMonster(target);
        return true;
    }

    /// <summary>던전의 잔여 공격을 취소하고 입장 전 쿨타임을 복원한 뒤 일반 몬스터 또는 계층 입구를 다시 연다.</summary>
    public void LeaveDungeon()
    {
        if (!IsInDungeon)
        {
            return;
        }

        EndCombat();
        SkillManager.Instance.RestoreStageCooldowns();
        IsInDungeon = false;
        ChangeStage(_currentStage);
    }

    /// <summary>독립 전투 전환 시 이전 검기와 연속 공격을 무효화하고 정령의 공격 주기를 새로 시작한다.</summary>
    private void EndCombat()
    {
        CombatId++;
        Player.Instance.spirit.ResetCombat();
    }

    /// <summary>계층 문을 열거나 다른 스테이지로 갈 때 직전 보스의 시간 초과를 취소한다.</summary>
    private void StopBossTimer()
    {
        if (_bossRoutine != null)
        {
            StopCoroutine(_bossRoutine);
            _bossRoutine = null;
        }
    }

    /// <summary>첫 전투를 시작하기 전에 유물 해금에 필요한 역대 최고층과 이번 회차 정산 최고층을 복원한다.</summary>
    internal void RestoreStageRecords(SaveData data)
    {
        _highestStage = Math.Max(1, data.GetHighestReachedStage());
        _rewardStage = data.rewardStage;
    }

    /// <summary>이번 회차 최고층을 갱신하고 새 편성으로 대상을 교체한다. 일반 처치로 전진할 때는 복귀 안내를 유지한다.</summary>
    public void ChangeStage(int stage)
    {
        using var previous = _assets.ActivateGroup(stage);
        bool stageChanged = _currentStage != stage;
        bool leavingBattle = _layer.IsFighting || _layer.IsTraining;
        StopBossTimer();
        if (leavingBattle)
        {
            EndCombat();
        }
        bool advancing = _isClear && _layer.IsInactive && stage == _currentStage + 1;
        _layer.Close(keepTimeout: advancing && stage % StageProgression.StagesPerGroup != 0);
        if (stageChanged || leavingBattle)
        {
            DropManager.Instance.SettleGold();
        }

        _currentStage = stage;
        _rewardStage = Math.Max(_rewardStage, stage);
        _isClear = false;
        UpdateClearedLayerCount();
        if (_layer.TryOpenGate(stage))
        {
            if (!leavingBattle)
            {
                EndCombat();
            }
            HUDManager.Instance.UpdateStageBackground(stage, _stageConfig.stageRegions);
            OnChangedStage?.Invoke(stage);
            return;
        }

        MonsterData monster = _generator.CreateStageMonster(stage);
        _currentMonster.InitializeMonster(monster);
        _assets.ReleaseTrainingGroup();
        HUDManager.Instance.UpdateStageUI(stage, monster.isBoss, _stageConfig.stageRegions);
        OnChangedStage?.Invoke(stage);
        if (monster.isBoss)
        {
            if (stageChanged && GameManager.Instance != null && GameManager.Instance.IsGameInitialized)
            {
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.BossAppear);
            }
            StartBossTimer();
        }
    }

    [Header("보스 제한시간")]
    [SerializeField] private float _bossTimeLimit = 5f;

    /// <summary>시간 초과 시 계층 입구 또는 일반 보스 구간 처음으로 이동하고 실제 복귀 위치를 표시한다.</summary>
    private IEnumerator RunBossTimerRoutine(int bossStage)
    {
        HUDManager hud = HUDManager.Instance;
        float duration = IsLayerBoss ? _layer.TimeLimit : _bossTimeLimit;
        float remainingTime = duration;

        while (remainingTime > 0f)
        {
            hud.UpdateBossTimerUI(remainingTime / duration);
            float playerDelta = Time.deltaTime;
            float bossDelta = _currentMonster.IsFrozen ? 0f : playerDelta;
            _layer.UpdateBattle(remainingTime, bossDelta, playerDelta);
            remainingTime -= bossDelta;
            yield return null;
        }

        if (_isClear || _currentStage != bossStage)
        {
            yield break;
        }

        hud.UpdateBossTimerUI(0f);
        _bossRoutine = null;

        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.BossTimeout);

        if (_layer.IsFighting)
        {
            ReturnToGate();
        }
        else
        {
            ChangeStage(StageProgression.GetGroupStart(bossStage));
        }
        _layer.ShowTimeout(_currentStage);
    }
}

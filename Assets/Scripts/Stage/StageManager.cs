using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;
using System;
using System.Collections;

public class StageManager : SingleTon<StageManager>
{
    public event Action<int> OnChangedStage;
    public event Action OnLayerCleared; // 계층 보스 처치와 보상 정산이 확정된 순간을 알린다.
    public event Action OnGoldSettled; // 보유 골드 반영 후 바닥 동전의 흡수 연출을 요청한다.
    [SerializeField] private List<StageData> _stageDatas = new List<StageData>();

    [FormerlySerializedAs("stageConfig")]
    [Header("StageConfig")]
    [SerializeField] private StageConfig _stageConfig;

    [Header("필드")]
    [SerializeField] private int _currentStage = 1;
    [SerializeField] private bool _isClear = false;
    [SerializeField] private Monster _currentMonster;

    [SerializeField] private LayerBossEncounter _layer = new(); // 계층 도전의 설정과 전투 흐름을 관리한다.
    private StageDataGenerator _generator; // 일반 몬스터와 계층 보스의 전투 데이터를 생성한다.
    private Coroutine _bossRoutine; // 현재 적의 보스 제한시간을 관리한다.

    public int CombatId { get; private set; } // 계층 입구를 오갈 때 이전 전투의 예약 공격을 구분한다.
    public PartyDebuffs Debuffs => _layer?.Debuffs;
    public bool IsTraining => _layer.IsTraining;
    public bool IsLayerBoss => _layer?.IsBossActive == true;
    public List<StageData> StageDatas => _stageDatas;
    public int CurrentStage => _currentStage;
    public int ResumeStage => IsLayerBoss && _isClear ? _currentStage + 1 : _currentStage; // 계층 승리 연출 중에도 다음 단계에서 재개한다.
    public bool IsClear => _isClear;
    public Monster CurrentMonster => _currentMonster;
    public StageConfig StageConfig => _stageConfig;

    /// <summary>공용 전투 대상을 연결하고 훈련 종료, 보스 도전과 스테이지 이동을 구독한다.</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
        {
            return;
        }

        _generator = new StageDataGenerator(_stageConfig);
        _currentMonster.Defeated += HandleMonsterDied;
        _layer.Initialize(_currentMonster, _generator);
        _layer.TrainingRemovalRequested += ReturnToGate;
        _layer.BattleStarted += StartBossTimer;
        _layer.VictoryCompleted += ChangeStage;
        OnChangedStage += Player.Instance.spirit.HandleStageChanged;
        OnChangedStage += ArtifactProgressTracker.Instance.UpdateHighestStage;
    }

    /// <summary>씬을 떠날 때 훈련, 전투와 스테이지 이동 구독을 해제한다.</summary>
    protected override void OnDestroy()
    {
        if (_currentMonster != null)
        {
            _currentMonster.Defeated -= HandleMonsterDied;
        }
        if (_layer != null)
        {
            _layer.TrainingRemovalRequested -= ReturnToGate;
            _layer.BattleStarted -= StartBossTimer;
            _layer.VictoryCompleted -= ChangeStage;
            _layer.Dispose();
        }
        base.OnDestroy();
    }

    /// <summary>계층 승리는 즉시 정산하고 일반 처치 효과는 마지막 타격이 끝난 뒤 전달한다.</summary>
    private void HandleMonsterDied(float delay, Action<Monster> nextTargetEffect)
    {
        if (_isClear)
        {
            return;
        }

        _isClear = true;
        StopBossTimer();
        if (IsLayerBoss)
        {
            EndCombat();
            SettleGold();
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

    /// <summary>다음 단계가 계층 입구이면 처치 후속 효과를 보류하지 않고 끝낸다.</summary>
    private void AdvanceAfterDefeat(Action<Monster> nextTargetEffect)
    {
        ChangeStage(_currentStage + 1);
        if (!_currentMonster.IsDie)
        {
            nextTargetEffect?.Invoke(_currentMonster);
        }
    }

    /// <summary>샌드백 제거와 도전 실패 시 같은 단계에서 잔여 공격을 취소하고 골드를 한 번 정산한다.</summary>
    private void ReturnToGate()
    {
        StopBossTimer();
        EndCombat();
        _layer.ReturnToGate();
        SettleGold();
        SaveDataChanges.Notify();
    }

    /// <summary>일반 보스와 계층 보스 모두 전투가 준비된 시점부터 제한 시간을 시작한다.</summary>
    private void StartBossTimer()
    {
        _isClear = false;
        _bossRoutine = StartCoroutine(RunBossTimerRoutine(_currentStage));
    }

    /// <summary>계층 전투 경계에서만 이전 검기와 연속 공격을 무효화하고 정령의 공격 주기를 새로 시작한다.</summary>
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

    /// <summary>이동과 저장 복원 모두 계층 입구를 먼저 판정하고 일반 전투일 때만 적을 생성한다.</summary>
    public void ChangeStage(int stage)
    {
        bool stageChanged = _currentStage != stage;
        bool leavingBattle = _layer.IsFighting || _layer.IsTraining;
        StopBossTimer();
        if (leavingBattle)
        {
            EndCombat();
        }
        _layer.Close();
        if (stageChanged || leavingBattle)
        {
            SettleGold();
        }

        _currentStage = stage;
        _isClear = false;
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

        SpawnMonster(stage);
        bool isBoss = _currentMonster.currentMonsterData.isBoss;
        HUDManager.Instance.UpdateStageUI(stage, isBoss, _stageConfig.stageRegions);
        OnChangedStage?.Invoke(stage);
        if (isBoss)
        {
            if (stageChanged && GameManager.Instance != null && GameManager.Instance.IsGameInitialized)
            {
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.BossAppear);
            }
            StartBossTimer();
        }
    }

    /// <summary>
    /// 누적 골드를 지급하고 정산 소리와 동전 연출을 요청한다.
    /// </summary>
    private void SettleGold()
    {
        double gold = DropManager.Instance.CollectPendingGold();
        if (gold <= 0)
        {
            return;
        }

        ScoreManager.Instance.AddGold(gold);
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.GoldCollect);
        OnGoldSettled?.Invoke();
        ViewContainer.Instance.gameView.ShowAdditionScoreText(gold);
    }

    /// <summary>
    /// 스테이지 데이터를 생성해 현재 몬스터를 초기화한다.
    /// </summary>
    private void SpawnMonster(int stage)
    {
        StageData stageData = _generator.Generate(stage);
        MonsterData monsterData = stageData.monsterData;
        _currentMonster.InitializeMonster(monsterData);
    }

    [Header("보스 제한시간")]
    [SerializeField] private float _bossTimeLimit = 5f;

    /// <summary>제한 시간이 끝나면 계층 보스는 입구로, 일반 보스는 5단계 구간의 처음으로 돌아간다.</summary>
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
            yield break;
        }
        ChangeStage(bossStage - 4);
    }
}

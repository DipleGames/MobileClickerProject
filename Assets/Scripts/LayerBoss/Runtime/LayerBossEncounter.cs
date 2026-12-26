using System;
using System.Collections;
using UnityEngine;

/// <summary>계층 입구에서 훈련과 보스 도전을 전환하고 컷신과 전투의 수명을 관리한다.</summary>
[Serializable]
public sealed class LayerBossEncounter : IDisposable
{
    private enum State
    {
        Inactive,
        Gate,
        Training,
        Intro,
        Fighting,
        Victory
    }

    [SerializeField] private LayerGateView _gateView; // 계층 입구의 도전 및 훈련 선택
    [SerializeField] private TrainingView _trainingView; // 훈련 측정과 정산
    [SerializeField] private LayerBossView _view; // 보스 컷신과 전투 연출
    [SerializeField] private BossPatternView _patternView; // 패턴 예고, 보스 강화와 아군 상태 표시
    [SerializeField] private LayerBossCatalog _catalog; // 스테이지별 보스와 등급 설정
    [SerializeField, Min(1f)] private float _timeLimit = 60f; // 컷신이 끝난 뒤부터 적용할 전투 제한 시간(초)

    private Monster _monster; // 일반 스테이지와 공유하는 공격 대상
    private StageDataGenerator _generator; // 스테이지별 보스 데이터 생성
    private LayerBossBattle _battle; // 현재 도전에서만 사용하는 전투 상태

    private State _state; // 현재 도전 단계
    private LayerBossChallenge _challenge; // 도전부터 격파까지 유지할 보스와 등급
    private Coroutine _cutscene; // 강제 이동 시 중단할 컷신
    private MonsterData _dummy; // 다음 소환을 위해 입구에서 준비한 독립 전투 데이터

    public event Action TrainingRemovalRequested; // 샌드백 제거 시 전투 종료와 정산 요청
    public event Action BattleStarted; // 타이머 시작 요청
    public event Action<int> VictoryCompleted; // 다음 스테이지 이동 요청

    public float TimeLimit => _timeLimit;
    public bool IsInactive => _state == State.Inactive;
    public bool IsAtGate => _state == State.Gate;
    public bool IsTraining => _state == State.Training;
    public bool CanLeaveForDungeon => IsInactive || IsAtGate;
    public bool IsFighting => _state == State.Fighting;
    public PartyDebuffs Debuffs => IsFighting ? _battle.Debuffs : null;
    public bool IsBossActive => IsFighting || _state == State.Victory;

    /// <summary>공유 대상과 생성기를 받고 입구와 훈련에 필요한 버튼을 연결한다.</summary>
    public void Initialize(Monster monster, StageDataGenerator generator)
    {
        _monster = monster;
        _generator = generator;
        _gateView.ChallengeRequested.AddListener(HandleChallengeRequested);
        _gateView.SummonRequested.AddListener(StartTraining);
        _trainingView.RemovalRequested.AddListener(RequestTrainingRemoval);
    }

    /// <summary>도전 가능한 입구에만 일반 몬스터 대신 계층 선택 화면을 연다.</summary>
    public bool TryOpenGate(int stage)
    {
        if (_catalog == null || !_catalog.TryGetChallenge(stage, out _challenge))
        {
            return false;
        }

        ShowGate();
        return true;
    }

    /// <summary>훈련 종료나 보스 실패 후 같은 계층의 입구로 복귀한다.</summary>
    public void ReturnToGate()
    {
        if (IsFighting)
        {
            _battle.End();
            _battle = null;
            _view.Hide();
        }
        else if (IsTraining)
        {
            _trainingView.Hide();
        }
        ShowGate();
    }

    /// <summary>공격 대상을 비우고 입구에 계층 번호와 샌드백 소환 가능 여부를 전달한다.</summary>
    private void ShowGate()
    {
        _state = State.Gate;
        _monster.DeactivateTarget(_view.Portrait);
        _dummy = _generator.CreateTrainingDummy();
        HUDManager.Instance.ShowLayerGate(_challenge.Stage);
        _gateView.Show(_challenge.Layer, _dummy != null);
    }

    /// <summary>훈련 대상에게만 무한 체력과 새 측정기를 부여한다.</summary>
    private void StartTraining()
    {
        if (_state != State.Gate || _dummy == null || GameManager.Instance.IsPaused)
        {
            return;
        }

        _state = State.Training;
        _gateView.Hide();
        var defense = new TrainingDummyDefense();
        _monster.InitializeMonster(_dummy, defense: defense);
        _trainingView.Show(defense.Meter);
    }

    /// <summary>훈련 중인 경우에만 스테이지 관리자에게 제거와 정산을 맡긴다.</summary>
    private void RequestTrainingRemoval()
    {
        if (IsTraining && !GameManager.Instance.IsPaused)
        {
            TrainingRemovalRequested?.Invoke();
        }
    }

    /// <summary>샌드백이 없는 입구에서만 도전 요청을 받아 컷신을 시작한다.</summary>
    private void HandleChallengeRequested()
    {
        if (_state != State.Gate || GameManager.Instance.IsPaused)
        {
            return;
        }

        _state = State.Intro;
        _gateView.Hide();
        _view.PrepareChallenge(_challenge);
        _cutscene = _view.StartCoroutine(EnterBattleRoutine());
    }

    /// <summary>컷신이 끝나면 새 보스와 패턴을 준비하고 스킬 쿨타임을 초기화한 뒤 제한 시간을 시작한다.</summary>
    private IEnumerator EnterBattleRoutine()
    {
        yield return _view.PlayIntro();
        _cutscene = null;

        LayerBossDefinition definition = _challenge.Boss;
        MonsterData boss = _generator.CreateLayerBoss(_challenge.Stage, definition.monster, _challenge.HealthMultiplier);
        _battle = new LayerBossBattle(_monster, _view, _patternView);
        _battle.Begin(boss, _challenge);
        SkillManager.Instance.ResetLayerCooldowns();
        HUDManager.Instance.ShowLayerBoss(_challenge.Name);
        _state = State.Fighting;
        BattleStarted?.Invoke();
    }

    /// <summary>계층 보스가 싸우는 동안에만 남은 시간과 전투를 갱신한다.</summary>
    public void UpdateBattle(float remainingTime, float bossDelta, float playerDelta)
    {
        if (!IsFighting)
        {
            return;
        }

        _view.ShowRemainingTime(remainingTime);
        _battle.Tick(bossDelta, playerDelta);
    }

    /// <summary>처치 즉시 패턴과 상태 이상을 해제하고 승리 연출을 시작한다.</summary>
    public void PlayVictory(float hitDelay)
    {
        _battle.End();
        _state = State.Victory;
        _cutscene = _view.StartCoroutine(PlayVictoryRoutine(hitDelay));
    }

    /// <summary>퇴장 후 스테이지를 이동하고 기존 도전 정보로 격파 명패를 띄운다.</summary>
    private IEnumerator PlayVictoryRoutine(float hitDelay)
    {
        if (hitDelay > 0f)
        {
            yield return new WaitForSeconds(hitDelay);
        }
        yield return _view.PlayDefeat();

        // 스테이지 이동 중 Close가 호출되므로 끝난 컷신을 먼저 해제한다.
        _cutscene = null;
        LayerBossChallenge cleared = _challenge;
        VictoryCompleted?.Invoke(cleared.Stage + 1);
        _view.ShowLayerStart(cleared.Name, cleared.Layer + 1);
    }

    /// <summary>다른 스테이지로 이동할 때 전투와 컷신을 먼저 중단하고 사용 중이던 화면을 닫는다.</summary>
    public void Close()
    {
        if (_state == State.Inactive)
        {
            return;
        }

        State previous = _state;
        CancelEncounter();
        switch (previous)
        {
            case State.Gate:
                _gateView.Hide();
                break;
            case State.Training:
                _trainingView.Hide();
                break;
            default:
                _view.Hide();
                break;
        }
    }

    /// <summary>활성 컷신과 보스 전투를 중단하고 이번 계층의 참조를 비운다.</summary>
    private void CancelEncounter()
    {
        if (_cutscene != null && _view != null)
        {
            _view.StopCoroutine(_cutscene);
        }
        if (IsFighting)
        {
            _battle.End();
        }

        _cutscene = null;
        _dummy = null;
        _battle = null;
        _challenge = default;
        _state = State.Inactive;
    }

    /// <summary>씬 종료 시 남아 있는 화면의 버튼 구독과 전투를 정리한다.</summary>
    public void Dispose()
    {
        if (_gateView != null)
        {
            _gateView.ChallengeRequested.RemoveListener(HandleChallengeRequested);
            _gateView.SummonRequested.RemoveListener(StartTraining);
        }
        if (_trainingView != null)
        {
            _trainingView.RemovalRequested.RemoveListener(RequestTrainingRemoval);
        }
        CancelEncounter();
    }
}

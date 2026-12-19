using System;
using System.Collections;
using UnityEngine;

/// <summary>계층 문을 열고 등장 컷신, 전투, 승리 컷신을 순서대로 진행한다.</summary>
[Serializable]
public sealed class LayerBossEncounter : IDisposable
{
    private enum State
    {
        Inactive,
        Gate,
        Intro,
        Fighting,
        Victory
    }

    private const int StagesPerLayer = 50; // 계층당 일반 스테이지 수

    [SerializeField] private LayerBossView _view; // 도전 버튼과 컷신
    [SerializeField] private SelenePatternView _patternView; // 보호막과 용사 상태 표시
    [SerializeField] private MonsterData _boss; // 보스 원본 데이터
    [SerializeField, Min(1f)] private float _healthMultiplier = 30f; // 일반 몬스터 대비 체력 배율
    [SerializeField, Min(1f)] private float _timeLimit = 30f; // 컷신을 제외한 제한 시간(초)

    private Monster _monster; // 일반 스테이지와 공유하는 공격 대상
    private StageDataGenerator _generator; // 스테이지별 보스 데이터 생성
    private SeleneBattle _battle; // 세레네 전투와 패턴

    private State _state; // 현재 도전 단계
    private int _gateStage; // 계층 문이 열린 스테이지
    private Coroutine _cutscene; // 강제 이동 시 중단할 컷신
    private Action<Monster> _entryEffect; // 직전 보스 처치로 다음 적에게 넘어온 효과

    public event Action BattleStarted; // 타이머 시작 요청
    public event Action<int> VictoryCompleted; // 다음 스테이지 이동 요청

    public float TimeLimit => _timeLimit;
    public bool IsFighting => _state == State.Fighting;
    public bool IsBossActive => IsFighting || _state == State.Victory;

    /// <summary>씬의 전투 대상과 화면을 연결하고 도전 입력을 구독한다.</summary>
    public void Initialize(Monster monster, StageDataGenerator generator)
    {
        _monster = monster;
        _generator = generator;
        _battle = new SeleneBattle(monster, _view, _patternView);
        _view.ChallengeRequested += HandleChallengeRequested;
    }

    /// <summary>현재 스테이지가 계층의 마지막인지 확인한다.</summary>
    public static bool IsGateStage(int stage)
    {
        return stage % StagesPerLayer == 0;
    }

    /// <summary>일반 보스를 숨기고 도전 버튼을 표시한다.</summary>
    public void OpenGate(int stage, Action<Monster> entryEffect)
    {
        _gateStage = stage;
        _entryEffect = entryEffect;
        _state = State.Gate;

        _monster.HideDefeatedMonster();
        HUDManager.Instance.UpdateBossTimerUI(0f);
        _view.ShowGate(stage / StagesPerLayer);
    }

    /// <summary>도전 대기 중 첫 입력에만 등장 컷신을 시작한다.</summary>
    private void HandleChallengeRequested()
    {
        if (_state != State.Gate || GameManager.Instance.IsPaused)
        {
            return;
        }

        _state = State.Intro;
        _cutscene = _view.StartCoroutine(EnterBattleRoutine());
    }

    /// <summary>컷신이 끝나면 전투와 타이머를 시작하고 직전 처치 효과를 전달한다.</summary>
    private IEnumerator EnterBattleRoutine()
    {
        yield return _view.PlayIntro();
        _cutscene = null;

        MonsterData boss = _generator.CreateLayerBoss(_gateStage, _boss, _healthMultiplier);
        _battle.Begin(boss);
        _state = State.Fighting;
        BattleStarted?.Invoke();

        // 이전 적의 저주로 보스가 즉사할 수 있어 호출 전에 예약을 비운다.
        var effect = _entryEffect;
        _entryEffect = null;
        effect?.Invoke(_monster);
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

    /// <summary>마지막 타격과 퇴장을 보여 준 뒤 새 전장 위에 계층 명패를 띄운다.</summary>
    private IEnumerator PlayVictoryRoutine(float hitDelay)
    {
        if (hitDelay > 0f)
        {
            yield return new WaitForSeconds(hitDelay);
        }
        yield return _view.PlayDefeat();

        // 스테이지 이동 중 Close가 호출되므로 끝난 컷신을 먼저 해제한다.
        _cutscene = null;
        int nextLayer = _gateStage / StagesPerLayer + 1;
        VictoryCompleted?.Invoke(_gateStage + 1);
        _view.ShowLayerStart(nextLayer);
    }

    /// <summary>일반 스테이지로 돌아갈 때 도전 화면을 닫는다.</summary>
    public void Close()
    {
        if (_state == State.Inactive)
        {
            return;
        }

        CancelEncounter();
        _view.Hide();
    }

    /// <summary>중단된 단계에 남아 있는 컷신, 전투 또는 예약 효과를 정리한다.</summary>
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
        _entryEffect = null;
        _state = State.Inactive;
    }

    /// <summary>씬 종료 시 입력 구독을 해제하고 진행 중인 도전을 중단한다.</summary>
    public void Dispose()
    {
        if (_view != null)
        {
            _view.ChallengeRequested -= HandleChallengeRequested;
        }
        CancelEncounter();
    }
}

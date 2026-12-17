using UnityEngine;
using UnityEngine.Serialization;
using System.Collections.Generic;
using System;
using System.Collections;

public class StageManager : SingleTon<StageManager>
{
    // 나중에 이벤트 처리 용
    public event Action<int> OnChangedStage;
    public event Action OnGoldSettled; // 보유 골드 반영 후 바닥 동전의 흡수 연출을 요청한다.
    [SerializeField] private List<StageData> _stageDatas = new List<StageData>();

    [FormerlySerializedAs("stageConfig")]
    [Header("StageConfig")]
    [SerializeField] private StageConfig _stageConfig;

    [Header("필드")]
    [SerializeField] private int _currentStage = 1;
    [SerializeField] private bool _isClear = false;
    [SerializeField] private Monster _currentMonster;


    // 읽기전용 프로퍼티
    public List<StageData> StageDatas => _stageDatas;
    public int CurrentStage => _currentStage;
    public bool IsClear => _isClear;
    public Monster CurrentMonster => _currentMonster;
    public StageConfig StageConfig => _stageConfig;

    
    private StageDataGenerator _generator;
    /// <summary>
    /// 싱글턴과 스테이지 데이터 생성기를 초기화한다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        OnChangedStage += SpawnMonster;
        OnChangedStage += HUDManager.Instance.UpdateStageUI;
        OnChangedStage += Player.Instance.spirit.HandleStageChanged;
        OnChangedStage += ArtifactProgressTracker.Instance.UpdateHighestStage;

        _generator = new StageDataGenerator(_stageConfig);
    }

    /// <summary>
    /// 몬스터 처치를 처리하고 다음 스테이지로 이동한다.
    /// </summary>
    public void HandleMonsterDied(bool isDie)
    {
        if (!isDie || _isClear)
        {
            return;
        }

        _isClear = true;

        // 몬스터 처치 즉시 다음 스테이지 이동
        ChangeStage(_currentStage + 1);
    }

    /// <summary>
    /// 실제 이동 전 골드를 정산하고 몬스터와 보스 제한시간 및 등장 소리를 설정한다.
    /// </summary>
    public void ChangeStage(int stage)
    {
        bool stageChanged = _currentStage != stage;
        if (_bossRoutine != null)
        {
            StopCoroutine(_bossRoutine);
            _bossRoutine = null;
        }

        if (stageChanged)
        {
            SettleGold();
        }

        _currentStage = stage;
        _isClear = false;

        OnChangedStage?.Invoke(stage);

        if (_currentMonster.currentMonsterData.isBoss)
        {
            if (stageChanged && GameManager.Instance != null && GameManager.Instance.IsGameInitialized)
            {
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.BossAppear);
            }
            _bossRoutine = StartCoroutine(RunBossTimerRoutine(stage));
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
    public void SpawnMonster(int stage)
    {
        StageData stageData = _generator.Generate(stage);
        MonsterData monsterData = stageData.monsterData;
        _currentMonster.InitializeMonster(monsterData);
    }

    private Coroutine _bossRoutine;
    [Header("보스 제한시간")]
    [SerializeField] private float _bossTimeLimit = 5f;

    /// <summary>보스전의 남은 시간 비율을 표시하고 시간 초과 시 효과음과 함께 해당 구간의 첫 스테이지로 돌아간다.</summary>
    private IEnumerator RunBossTimerRoutine(int bossStage)
    {
        HUDManager hud = HUDManager.Instance;
        float duration = _bossTimeLimit;
        float remainingTime = duration;

        while (remainingTime > 0f)
        {
            hud.UpdateBossTimerUI(remainingTime / duration);
            remainingTime -= Time.deltaTime;
            yield return null;
        }

        if (_isClear || _currentStage != bossStage)
        {
            yield break;
        }

        hud.UpdateBossTimerUI(0f);
        _bossRoutine = null;

        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.BossTimeout);

        int stage = ((bossStage / 5) - 1) * 5 + 1;
        ChangeStage(stage);
    }
}

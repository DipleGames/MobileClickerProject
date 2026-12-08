using System;
using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class GameManager : SingleTon<GameManager>
{
    private SaveData _saveData;
    private Coroutine _gameCoroutine;
    [SerializeField] private OfflineRewardPopup _offlineRewardPopup; // 게임 시작 시 오프라인 보상을 표시할 팝업
    private long _offlineReward; // 이번 접속에서 지급한 오프라인 골드
    private TimeSpan _offlineElapsed; // 마지막 저장 이후 경과 시간
    public bool IsGameInitialized { get; private set; }

    /// <summary>
    /// 모바일 프레임 목표를 설정하고 저장 데이터를 불러와 게임을 시작한다.
    /// </summary>
    void Start()
    {
        if (Application.isMobilePlatform)
        {
            Application.targetFrameRate = 60;
        }

        InitializeGame();
    }

    /// <summary>
    /// 저장된 게임 상태와 보상을 적용하고 게임 진행 및 저장 감시를 시작한다.
    /// </summary>
    void InitializeGame()
    {
        _saveData = LoadGameData(); // 데이터를 로드하고
        ScoreManager.Instance.CurrentScore = _saveData.currentScore;
        HUDManager.Instance.UpdateGoldUI(_saveData.currentScore);
        _gameCoroutine = StartCoroutine(RunStageProgressionRoutine(StageManager.Instance.CurrentStage));
        if (_offlineReward > 0 && _offlineRewardPopup != null)
        {
            _offlineRewardPopup.Show(_offlineReward, _offlineElapsed);
        }

        IsGameInitialized = true;
        SaveManager.Instance.StartTrackingProgress(StageManager.Instance);
    }

    /// <summary>
    /// 저장 데이터를 복원하고 유물 배율을 반영한 오프라인 보상을 지급한다.
    /// </summary>
    public SaveData LoadGameData()
    {
        _offlineReward = 0;
        _offlineElapsed = TimeSpan.Zero;
        SaveData saveData = SaveManager.Instance.LoadLocalSaveData();
        ApplySaveData(saveData);

        // 종료 시간을 불러와 리워드 적용
        if (!string.IsNullOrEmpty(saveData.lastSaveTime) && DateTime.TryParse(saveData.lastSaveTime, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastSaveTime))
        {
            TimeSpan elapsed = DateTime.UtcNow - lastSaveTime;
            if (elapsed.TotalSeconds >= 1)
            {
                _offlineElapsed = elapsed;
                double reward = elapsed.TotalSeconds * (1d + ArtifactManager.Instance.EffectSummary.OfflineRewardBonus);
                _offlineReward = reward >= long.MaxValue ? long.MaxValue : (long)reward;
                ScoreManager.Instance.ApplyOfflineGoldReward(saveData, _offlineReward);
            }
        }

        return saveData;

    }

    /// <summary>
    /// 저장 데이터 또는 기본값과 광고 축복을 각 매니저와 스킬 UI에 적용한다.
    /// </summary>
    void ApplySaveData(SaveData saveData)
    {
        // 스테이지 적용
        StageManager.Instance.ChangeStage(Mathf.Max(1, saveData.currentStage));

        // 어택 레벨 적용
        AttackManager.Instance.SetAttackLevel(saveData.currentAttackLevel);

        // 어택 레벨 적용
        AbilityManager.Instance.SetAbilityLevel(saveData.currentAbilityLevel);

        // 드랍확률 레벨 적용
        DropManager.Instance.SetDropLevel(saveData.currentDropLevel);

        // 정령 공격력, 공격속도 레벨 적용
        SpiritManager.Instance.SetSpiritUpgradeLevels(saveData.currentSpritAttackPowerLevel, saveData.currentSpritAttackIntervalLevel);
       
        // 버프 초기화
        BuffManager.Instance.InitializeBuffs(saveData.buffDatas);

        // 유물 진행도 초기화
        ArtifactProgressTracker.Instance.Initialize(saveData.artifactProgressData);

        // 유물 상태 불러오기
        ArtifactManager.Instance.InitializeArtifacts(saveData.artifactDatas);

        // 스킬 상태 불러오기
        SkillManager.Instance.InitializeSkills(saveData.skillDatas);

        // 스킬 패널 세팅
        ViewContainer.Instance.menuView.CreateSkillButtons();

        // 스킬 장착 상태 불러오기
        SkillManagement.Instance.RestoreEquippedSkills(saveData.equippedSkillIDs);
    }


    /// <summary>
    /// 스테이지를 시작하고 클리어를 기다리는 게임 진행 루틴을 실행한다.
    /// </summary>
    IEnumerator RunStageProgressionRoutine(int stage)
    {
        Debug.Log("루틴");
        while (true)
        {
            StageManager.Instance.ChangeStage(stage);
            yield return new WaitUntil(() => StageManager.Instance.IsClear);
            stage = StageManager.Instance.CurrentStage + 1;
        }
    }

    /// <summary>
    /// 실행 중인 스테이지 진행 코루틴을 중단하고 참조를 비운다.
    /// </summary>
    private void StopStageProgressionRoutine()
    {
        if (_gameCoroutine != null)
        {
            StopCoroutine(_gameCoroutine);
            _gameCoroutine = null;
        }
    }

    /// <summary>
    /// 게임을 멈춘다.
    /// </summary>
    public bool IsPaused => Time.timeScale == 0f;
    public void PauseGame()
    {
        Time.timeScale = 0f;
    }

    /// <summary>
    /// 게임을 재개한다.
    /// </summary>
    public void ResumeGame()
    {
        Time.timeScale = 1f;
    }

    public void ReturnToLobby()
    {
        SaveManager.Instance.SaveCurrentProgress(); // 데이터를 한번 저장하고 로비로간다.
        Time.timeScale = 1f;
        SceneManager.LoadScene("Lobby");
    }
}

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : SingleTon<GameManager>
{
    private SaveData _saveData;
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
    /// 게임 복원과 보상 지급을 마친 뒤 이번 씬의 저장과 계정별 랭킹 추적을 시작한다.
    /// </summary>
    void InitializeGame()
    {
        _saveData = LoadGameData(); // 데이터를 로드하고
        ScoreManager.Instance.CurrentScore = _saveData.currentScore;
        HUDManager.Instance.UpdateGoldUI(_saveData.currentScore);
        if (_offlineReward > 0 && _offlineRewardPopup != null)
        {
            _offlineRewardPopup.Show(_offlineReward, _offlineElapsed);
        }

        IsGameInitialized = true;
        StageManager stageManager = StageManager.Instance;
        SaveManager saveManager = SaveManager.Instance;
        saveManager.StartTrackingProgress(stageManager);
        GooglePlayManager.Instance.StartTrackingProgress(stageManager, saveManager.PlayerId,
            _saveData.artifactProgressData?.highestStage ?? 0);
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
    /// 스탯, 축복, 유물과 스킬을 복원한 뒤 첫 스테이지를 한 번 초기화한다.
    /// </summary>
    void ApplySaveData(SaveData saveData)
    {
        // 스탯 반영
        StatManager.Instance.InitializeStats(saveData);

        // 재련 반영
        RefinementManager.Instance.InitializeRefinement(saveData.refinementLevel);
       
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

        StageManager.Instance.ChangeStage(Mathf.Max(1, saveData.currentStage));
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

    /// <summary>로비 이동 시각을 기록하고 이번 게임의 저장 및 랭킹 구독을 종료한다.</summary>
    public void ReturnToLobby()
    {
        SaveManager.Instance.SaveAndStopTrackingProgress();
        GooglePlayManager.Instance.StopTrackingProgress();
        IsGameInitialized = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("Lobby");
    }
}

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : SingleTon<GameManager>
{
    [SerializeField] private OfflineRewardPopup _offlineRewardPopup; // 게임 시작 시 오프라인 보상을 표시할 팝업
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

    /// <summary>진행을 복원하고 복귀 보상을 반영한 잔액으로 저장과 랭킹 추적을 시작한다.</summary>
    private void InitializeGame()
    {
        SaveManager saveManager = SaveManager.Instance;
        SaveData data = saveManager.LoadLocalSaveData();
        ApplySaveData(data);

        var reward = OfflineRewardCalculator.Calculate(
            data, StatManager.Instance.Player, ArtifactManager.Instance.EffectSummary, DateTimeOffset.UtcNow);
        ScoreManager.Instance.RestoreGold(data.currentScore, reward.Gold);
        if (reward.Gold > 0 && _offlineRewardPopup != null)
        {
            _offlineRewardPopup.Show(reward.Gold, reward.Duration);
        }

        IsGameInitialized = true;
        StageManager stageManager = StageManager.Instance;
        saveManager.StartTrackingProgress(stageManager);
        GooglePlayManager.Instance.StartTrackingProgress(stageManager, saveManager.PlayerId,
            data.artifactProgressData?.highestStage ?? 0);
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

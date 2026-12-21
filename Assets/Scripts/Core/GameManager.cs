using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : SingleTon<GameManager>
{
    public bool IsGameInitialized { get; private set; }
    public Inventory Inventory { get; } = new();
    public bool IsPaused => Time.timeScale == 0f;

    /// <summary>
    /// 모바일 프레임 목표를 설정하고 저장 데이터를 불러와 게임을 시작한다.
    /// </summary>
    private void Start()
    {
        if (Application.isMobilePlatform)
        {
            Application.targetFrameRate = 60;
        }

        InitializeGame();
    }

    /// <summary>
    /// 로비에서 복귀 보상을 정산한 잔액과 진행을 복원한 뒤 저장과 랭킹 추적을 시작한다.
    /// </summary>
    private void InitializeGame()
    {
        SaveManager saveManager = SaveManager.Instance;
        SaveData data = saveManager.LoadLocalSaveData();
        ApplySaveData(data);

        // 복귀 보상과 광고 추가 지급액은 로비 저장본에 이미 포함되어 있다.
        GoldManager.Instance.RestoreGold(data.Gold);

        // 골드까지 복원한 뒤부터 진행 상황을 기록한다.
        IsGameInitialized = true;
        StageManager stageManager = StageManager.Instance;
        saveManager.StartTrackingProgress(stageManager);

        int highestStage = data.artifactProgressData?.highestStage ?? 0;
        GooglePlayManager.Instance.StartTrackingProgress(stageManager, saveManager.PlayerId, highestStage);
    }

    /// <summary>
    /// 스탯, 인벤토리와 재련 단계, 축복, 유물과 스킬을 복원한 뒤 첫 스테이지를 초기화한다.
    /// </summary>
    private void ApplySaveData(SaveData saveData)
    {
        // 스탯 반영
        StatManager.Instance.InitializeStats(saveData);

        // 재련석을 포함한 아이템은 현재 프로필의 인벤토리 한 곳에서 관리한다.
        Inventory.RestoreItems(saveData.itemDatas);

        // 재련 반영
        RefinementManager.Instance.InitializeRefinement(saveData.refinementLevel, Inventory);

        // 버프 초기화
        BuffManager.Instance.InitializeBuffs(saveData.buffDatas);

        // 유물 진행도 초기화
        ArtifactProgressTracker.Instance.Initialize(saveData.artifactProgressData);

        // 유물 상태 불러오기
        ArtifactManager.Instance.InitializeArtifacts(saveData.artifactDatas);

        // 스킬 상태 불러오기
        SkillManager.Instance.InitializeSkills(saveData.skillDatas);

        // 스킬 패널 세팅
        ViewContainer.Instance.skillView.CreateSkillButtons();

        // 스킬 장착 상태 불러오기
        SkillLoadout.Instance.RestoreEquippedSkills(saveData.equippedSkillIDs);

        // 저장된 스테이지 진입
        StageManager.Instance.ChangeStage(Mathf.Max(1, saveData.currentStage));
    }

    /// <summary>
    /// 게임을 멈춘다.
    /// </summary>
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

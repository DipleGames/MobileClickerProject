using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : SingleTon<GameManager>
{
    [SerializeField] private SkillView _skillView; // 스킬 복원 직후 카드를 연결할 게임 씬의 화면이다.
    [SerializeField] private SpiritAwakeningManager _awakening = new(); // 이 전투에서 현재 프로필의 정령 성장과 외형을 관리한다.
    private readonly CombatAssetCleanup _assetCleanup = new(); // 전투 씬에서 발생한 리소스 교체를 모아 정리한다.

    public SpiritAwakeningManager Awakening => _awakening;
    public bool IsGameInitialized { get; private set; }
    public Inventory Inventory { get; } = new();
    public bool IsPaused => Time.timeScale == 0f;

    /// <summary>첫 씬이 열리기 전에 모바일 로비와 전투의 목표 프레임을 60fps로 설정한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SetMobileFrameRate()
    {
        if (Application.isMobilePlatform)
        {
            Application.targetFrameRate = 60;
        }
    }

    /// <summary>메모리 경고 처리를 연결하고 저장 데이터를 불러와 게임을 시작한다.</summary>
    private void Start()
    {
        Application.lowMemory += _assetCleanup.HandleLowMemory;
        InitializeGame();
    }

    /// <summary>장비와 정령 외형이 교체된 뒤 Resources에서 읽은 이전 모션의 회수를 보류한다.</summary>
    public void RequestAssetCleanup()
    {
        _assetCleanup.Request();
    }

    /// <summary>던전 전환 화면이 완전히 덮인 구간에만 대기 중인 리소스를 회수한다.</summary>
    internal void ReleaseCoveredAssets()
    {
        _assetCleanup.ReleasePending();
    }

    /// <summary>대기 중인 회수가 있을 때만 전투 전환과 입력 처리가 끝난 시점의 상태를 확인한다.</summary>
    private void LateUpdate()
    {
        if (!IsGameInitialized || !_assetCleanup.HasPending)
        {
            return;
        }
        StageManager stage = StageManager.Instance;
        if (stage != null)
        {
            _assetCleanup.UpdatePending(!IsPaused && stage.IsAtLayerGate, !IsPaused && stage.IsRegularBattle);
        }
    }

    /// <summary>
    /// 선택한 진행과 잔액을 복원한 뒤 미정산 복귀 구간, 저장과 랭킹 추적을 시작한다.
    /// </summary>
    private void InitializeGame()
    {
        SaveManager saveManager = SaveManager.Instance;
        SaveData data = saveManager.LoadLocalSaveData();
        ApplySaveData(data);

        // 로비에서 확정한 복귀 보상과 광고 추가 지급액만 잔액에 포함되어 있다.
        GoldManager.Instance.RestoreGold(data.Gold);

        // 골드까지 복원한 뒤부터 진행 상황을 기록한다.
        IsGameInitialized = true;
        StageManager stageManager = StageManager.Instance;
        saveManager.StartTrackingProgress(stageManager, data);

        int highestStage = data.artifactProgressData?.highestStage ?? 0;
        GooglePlayManager.Instance.StartTrackingProgress(stageManager, saveManager.PlayerId, highestStage);
    }

    /// <summary>
    /// 스탯, 인벤토리와 정령 각성, 재련 단계, 축복, 유물별 진행도와 스킬을 복원하고 카드와 슬롯을 연결한 뒤 첫 스테이지를 초기화한다.
    /// </summary>
    private void ApplySaveData(SaveData saveData)
    {
        // 스탯 반영
        StatManager.Instance.InitializeStats(saveData);

        // 재련석을 포함한 아이템은 현재 프로필의 인벤토리 한 곳에서 관리한다.
        Inventory.RestoreItems(saveData.itemDatas);

        // 정령 외형과 먹이 진행도 복원
        _awakening.InitializeAwakening(saveData.spiritAwakening, Inventory, SaveManager.Instance);

        // 재련 반영
        RefinementManager.Instance.InitializeRefinement(saveData.refinementLevel, Inventory);

        // 버프 초기화
        BuffManager.Instance.InitializeBuffs(saveData.buffDatas);

        // 유물 진행도 초기화
        ArtifactProgressTracker.Instance.Initialize(saveData);

        // 유물 상태 불러오기
        ArtifactManager.Instance.InitializeArtifacts(saveData.artifactDatas);

        // 스킬 상태 불러오기
        SkillManager.Instance.InitializeSkills(saveData.skillDatas);

        // 스킬 패널 세팅
        _skillView.CreateSkillButtons();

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

    /// <summary>전투 씬이 종료되면 메모리 경고와 정령 각성, 인벤토리 구독을 해제한다.</summary>
    protected override void OnDestroy()
    {
        Application.lowMemory -= _assetCleanup.HandleLowMemory;
        _awakening?.ReleaseAwakening();
        base.OnDestroy();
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

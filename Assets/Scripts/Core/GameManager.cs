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
    internal RebirthService Rebirth { get; private set; } // 현재 전투의 환생과 각인 저장을 담당한다.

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
    /// 진행과 잔액을 복원한 뒤 환생과 저장을 연결하고 스테이지 관리자의 최고 기록으로 랭킹 추적을 시작한다.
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
        Rebirth = new RebirthService(saveManager, stageManager, StatManager.Instance);
        saveManager.StartTrackingProgress(stageManager, data);

        GooglePlayManager.Instance.StartTrackingProgress(stageManager, saveManager.PlayerId);
    }

    /// <summary>
    /// 유물 해금 검사 전에 층 기록을 복원하고 스킬 슬롯 연결 후 저장된 스테이지에서 전투를 시작한다.
    /// </summary>
    private void ApplySaveData(SaveData saveData)
    {
        // 재련과 유물이 초기화될 때도 환생 전의 최고 기록을 사용한다.
        StageManager stageManager = StageManager.Instance;
        stageManager.RestoreStageRecords(saveData);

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
        stageManager.ChangeStage(Mathf.Max(1, saveData.currentStage));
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

    /// <summary>확인한 층과 영혼석 수량으로 환생을 저장한 뒤 이전 회차의 추적을 종료하고 전투 씬을 다시 연다.</summary>
    internal bool TryRestartAfterRebirth(int confirmedStage, long confirmedReward)
    {
        if (!IsGameInitialized || !IsPaused)
        {
            return false;
        }

        if (!Rebirth.TryRebirth(confirmedStage, confirmedReward))
        {
            return false;
        }

        // 이전 회차의 프레임 종료 저장이 방금 기록한 환생 결과를 덮어쓰지 않게 한다.
        IsGameInitialized = false;
        SaveManager.Instance.StopTrackingProgress();
        GooglePlayManager.Instance.StopTrackingProgress();

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.name);
        return true;
    }

    /// <summary>전투 진행을 저장한 경우에만 랭킹 추적을 종료하고 로비로 이동한다.</summary>
    public bool TryReturnToLobby()
    {
        if (!SaveManager.Instance.TrySaveAndStopTrackingProgress())
        {
            return false;
        }

        GooglePlayManager.Instance.StopTrackingProgress();
        IsGameInitialized = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene("Lobby");
        return true;
    }
}

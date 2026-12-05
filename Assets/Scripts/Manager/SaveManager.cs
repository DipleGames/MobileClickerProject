using System;
using System.Collections;
using UnityEngine;

public class SaveManager : SingleTon<SaveManager>
{
    public string savePath; // 로컬 저장 파일 경로
    private LocalSaveService _localSaveService; // 로컬 JSON 저장을 담당하는 서비스
    private CloudSaveService _cloudSaveService; // 클라우드 저장 및 동기화를 담당하는 서비스
    private SaveProfileService _profiles; // 계정별 백업과 기존 공용 저장 연결을 담당하는 서비스
    private StageManager _trackedStageManager; // 진행 이벤트를 구독한 게임의 스테이지 매니저
    private int _lastObservedStage; // 마지막으로 확인한 스테이지
    private Coroutine _pendingProgressSave; // 현재 프레임 종료 후 진행을 저장하는 코루틴

    public LocalSaveService LocalSaveService => _localSaveService;
    public CloudSaveService CloudSaveService => _cloudSaveService;
    public SaveProfileService Profiles => _profiles;
    public string PlayerId { get; private set; }

    /// <summary>
    /// 로비 진입 전 저장 매니저를 준비한다.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateManager()
    {
        if (Instance != null)
        {
            return;
        }
        GameObject managerObject = new GameObject(nameof(SaveManager));
        managerObject.AddComponent<SaveManager>();
    }

    /// <summary>
    /// 계정별 백업과 클라우드 서비스를 준비하고 씬 이동 후에도 유지한다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
        {
            return;
        }
        _profiles = new SaveProfileService(Application.persistentDataPath);
        _localSaveService = _profiles.Open(null);
        savePath = _localSaveService.SavePath;
        _cloudSaveService = new CloudSaveService(() => GooglePlayManager.Instance != null
            ? GooglePlayManager.Instance.GetAuthenticatedPlayerId() : null);
        _cloudSaveService.OnSaved += HandleCloudSaved;
        SaveDataChanges.Changed += HandleSaveDataChanged;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 로비에서 확인한 계정의 백업을 선택하고 다른 계정의 요청을 무효화한다.
    /// </summary>
    public void SelectProfile(string playerId)
    {
        _cloudSaveService.BindAccount(playerId);
        PlayerId = playerId;
        _localSaveService = _profiles.Open(playerId);
        savePath = _localSaveService.SavePath;
    }

    /// <summary>
    /// 클라우드가 접수한 진행을 기록해 다음 접속에서 미반영 백업을 구분한다.
    /// </summary>
    private void HandleCloudSaved(string playerId, string json)
    {
        if (PlayerId != playerId || !SaveDataComparison.TryRead(json, out SaveData data))
        {
            return;
        }
        try
        {
            _localSaveService.RecordCloudSnapshot(data);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"클라우드 접수 후 백업 기준 기록 실패: {exception.Message}");
        }
    }

    /// <summary>
    /// 게임 종료 시 진행 상태를 저장한다.
    /// </summary>
    private void OnApplicationQuit()
    {
        SaveCurrentProgress();
    }

    /// <summary>
    /// 백그라운드 전환 시 백업을 남기고 복귀 시 미완료 업로드를 다시 시도한다.
    /// </summary>
    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            SaveCurrentProgress();
        }
        else
        {
            _cloudSaveService?.RetryPending();
        }
    }

    /// <summary>
    /// 같은 진행 데이터를 로컬에 기록하고 클라우드 저장을 요청한다.
    /// </summary>
    public void Save(SaveData saveData)
    {
        try
        {
            _localSaveService.Save(saveData);
        }
        catch (Exception exception)
        {
            Debug.LogError($"로컬 백업 저장 실패: {exception}");
        }

        _cloudSaveService.RequestSave(saveData);
    }

    /// <summary>
    /// 본 저장 파일과 복구 후보를 검사하고 필요한 경우 복구한다.
    /// </summary>
    public void RecoverSaveFile()
    {
        _localSaveService.RecoverSaveFile();
    }

    /// <summary>
    /// 복구 검사를 거친 로컬 저장 데이터를 반환한다.
    /// </summary>
    public SaveData LoadLocalSaveData()
    {
        return _localSaveService.Load();
    }

    /// <summary>
    /// 초기화가 끝난 게임 상태를 만들어 로컬 및 클라우드 저장 서비스에 전달한다.
    /// </summary>
    public void SaveCurrentProgress()
    {
        if (Instance != this || GameManager.Instance == null || !GameManager.Instance.IsGameInitialized)
        {
            return;
        }

        SaveData saveData = new SaveData()
        {
            currentStage = StageManager.Instance.CurrentStage,
            currentScore = ScoreManager.Instance.CurrentScore,
            currentAttackLevel = AttackManager.Instance.AttackLevel,
            currentAbilityLevel = AbilityManager.Instance.AbilityLevel,
            currentDropLevel = DropManager.Instance.DropLevel,
            currentSpritAttackPowerLevel = SpiritManager.Instance.SpiritAttackPowerLevel,
            currentSpritAttackIntervalLevel = SpiritManager.Instance.SpiritAttackIntervalLevel,
            lastSaveTime = DateTime.UtcNow.ToString("O"),
            skillDatas = SkillManager.Instance.GetSkillSaveData(),
            buffDatas = BuffManager.Instance.GetBuffSaveData(),
            artifactDatas = ArtifactManager.Instance.GetArtifactSaveData(),
            artifactProgressData = ArtifactProgressTracker.Instance.GetSaveData(),
            equippedSkillIDs = SkillManagement.Instance.GetEquippedSkillIds()
        };

        Save(saveData);
    }

    /// <summary>
    /// 클라우드 업로드를 중단하고 로컬 저장 파일과 복구용 파일을 삭제한다.
    /// </summary>
    public void DeleteSave()
    {
        _cloudSaveService.DisableUploads();
        _localSaveService.DeleteSave();
    }

    /// <summary>
    /// 진행 중인 클라우드 업로드의 응답 제한 시간만 확인한다.
    /// </summary>
    private void Update()
    {
        _cloudSaveService?.Tick();
    }

    /// <summary>
    /// 게임 초기화가 끝나면 스테이지 변경을 구독하고 첫 진행 저장을 예약한다.
    /// </summary>
    public void StartTrackingProgress(StageManager stageManager)
    {
        if (stageManager == null || _trackedStageManager == stageManager)
        {
            return;
        }
        if (_trackedStageManager != null)
        {
            _trackedStageManager.OnChangedStage -= HandleStageChanged;
        }
        if (_pendingProgressSave != null)
        {
            StopCoroutine(_pendingProgressSave);
            _pendingProgressSave = null;
        }
        _trackedStageManager = stageManager;
        _lastObservedStage = stageManager.CurrentStage;
        stageManager.OnChangedStage += HandleStageChanged;
        RequestProgressSave();
    }

    /// <summary>
    /// 실제 스테이지 변경 후 공통 진행 변경 알림을 보낸다.
    /// </summary>
    private void HandleStageChanged(int stage)
    {
        if (stage != _lastObservedStage)
        {
            _lastObservedStage = stage;
            SaveDataChanges.Notify();
        }
    }

    /// <summary>
    /// 게임 초기화 후 발생한 진행 변경을 프레임 종료 시 저장하도록 예약한다.
    /// </summary>
    private void HandleSaveDataChanged()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameInitialized)
        {
            RequestProgressSave();
        }
    }

    /// <summary>
    /// 같은 프레임의 중복 요청을 합쳐 이벤트 처리 후 저장한다.
    /// </summary>
    private void RequestProgressSave()
    {
        if (_pendingProgressSave == null)
        {
            _pendingProgressSave = StartCoroutine(SaveProgressAtEndOfFrame());
        }
    }

    /// <summary>
    /// 현재 프레임의 게임 상태 갱신이 끝난 뒤 진행을 저장한다.
    /// </summary>
    private IEnumerator SaveProgressAtEndOfFrame()
    {
        yield return new WaitForEndOfFrame();
        _pendingProgressSave = null;
        if (_trackedStageManager != null && _trackedStageManager == StageManager.Instance)
        {
            SaveCurrentProgress();
        }
    }

    /// <summary>
    /// 게임 진행과 클라우드 접수 이벤트의 구독을 해제한다.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }
        SaveDataChanges.Changed -= HandleSaveDataChanged;
        if (_trackedStageManager != null)
        {
            _trackedStageManager.OnChangedStage -= HandleStageChanged;
        }
        if (_cloudSaveService != null)
        {
            _cloudSaveService.OnSaved -= HandleCloudSaved;
        }
    }

    /// <summary>
    /// 본 저장 파일이 존재하는지 반환한다.
    /// </summary>
    public bool HasSaveData()
    {
        return _localSaveService.HasSaveData();
    }
}

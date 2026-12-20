using BreakInfinity;
using System;
using System.Collections;
using System.Collections.Generic;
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
    private long _saveRevision; // 마지막으로 로컬에 기록한 Revision이다.
    private List<string> _ancestors = new(); // 저장 이력을 복제해 게임 상태와 분리한다.
    private string _lastJson; // 변경 없는 요청에서 미완료 동기화를 재개할 저장본이다.
    private string _lastContentHash; // 마지막으로 로컬에 기록한 진행 해시다.
    private double _lastStandardGold; // 잔액이 그대로일 때 이전 저장본의 double 값을 보존한다.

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
        ClearSnapshot();
    }

    /// <summary>프로필을 바꾸거나 삭제할 때 이전 계정의 진행 이력과 잔액을 비운다.</summary>
    private void ClearSnapshot()
    {
        _lastContentHash = null;
        _lastJson = null;
        _lastStandardGold = 0;
        _saveRevision = 0;
        _ancestors.Clear();
    }

    /// <summary>마지막으로 읽거나 기록한 로컬 저장본을 다음 진행 비교의 기준으로 삼는다.</summary>
    private void RememberSnapshot(SaveData data, string json, string hash)
    {
        _lastContentHash = hash;
        _lastJson = json;
        _lastStandardGold = data.currentScoreExponent == 0 ? data.currentScore : 0;
        _saveRevision = data.saveRevision;
        _ancestors = data.saveAncestors == null ? new List<string>() : new List<string>(data.saveAncestors);
    }

    /// <summary>
    /// 게임 종료 시 진행 상태를 저장한다.
    /// </summary>
    private void OnApplicationQuit()
    {
        SaveCurrentProgress(true);
    }

    /// <summary>
    /// 백그라운드 전환 시 백업을 남기고 복귀 시 미완료 업로드를 다시 시도한다.
    /// </summary>
    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            SaveCurrentProgress(true);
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
        SaveSnapshot(saveData, false);
    }

    /// <summary>
    /// 내용이 같으면 일반 저장을 생략하고 수명 주기 저장은 시각을 갱신한다.
    /// </summary>
    private void SaveSnapshot(SaveData data, bool forceTime)
    {
        if (!SaveDataComparison.IsValid(data))
        {
            SaveDiagnostics.Warn("유효하지 않은 진행의 저장을 중단했습니다.");
            return;
        }
        string hash = SaveDataComparison.GetContentHash(data);
        bool changed = hash != _lastContentHash;
        if (!changed && !forceTime)
        {
            if (_lastJson != null)
            {
                _cloudSaveService.RequestSnapshot(_lastJson, _saveRevision.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + hash);
            }
            return;
        }
        data.saveRevision = _saveRevision;
        data.saveAncestors = new List<string>(_ancestors);
        if (changed)
        {
            if (_saveRevision == long.MaxValue)
            {
                SaveDiagnostics.Warn("저장 Revision의 허용 범위를 초과했습니다.");
                return;
            }
            data.saveRevision = _saveRevision + 1;
            if (_lastContentHash != null)
            {
                data.saveAncestors.Add(_saveRevision.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + _lastContentHash);
            }
            // 공통 시작점과 최근 클라우드 기준을 보존하면서 이력 크기를 제한한다.
            string anchor = _cloudSaveService.BaseHistoryKey;
            while (data.saveAncestors.Count > 128)
            {
                int index = data.saveAncestors[1] == anchor ? 2 : 1;
                data.saveAncestors.RemoveAt(index);
            }
        }
        string json = SaveDataComparison.Serialize(data);
        try
        {
            _localSaveService.SaveJson(json);
            RememberSnapshot(data, json, hash);
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"로컬 백업 저장 실패: {exception}");
            return;
        }
        _cloudSaveService.RequestSnapshot(json, SaveDataComparison.GetHistoryKey(data, hash));
    }

    /// <summary>
    /// 본 저장 파일과 복구 후보를 검사하고 필요한 경우 복구한다.
    /// </summary>
    public void RecoverSaveFile()
    {
        _localSaveService.RecoverSaveFile();
    }

    /// <summary>
    /// 계정별 로컬 저장을 읽고 로비에서 변환되지 않은 구형 진행은 백업 후 교체한다.
    /// </summary>
    public SaveData LoadLocalSaveData()
    {
        SaveData data = _localSaveService.Load();
        string json = SaveDataMigration.SerializeForReplacement(data);
        if (data.wasMigrated)
        {
            _localSaveService.Archive();
            _localSaveService.SaveJson(json);
            data.wasMigrated = false;
        }
        RememberSnapshot(data, json, SaveDataComparison.GetContentHash(data));
        return data;
    }

    /// <summary>
    /// 초기화가 끝난 게임 상태를 만들어 로컬 및 클라우드 저장 서비스에 전달한다.
    /// </summary>
    public void SaveCurrentProgress()
    {
        SaveCurrentProgress(false);
    }

    /// <summary>로비로 나가는 시각까지 저장한 뒤 현재 씬의 진행 추적을 끝낸다.</summary>
    public void SaveAndStopTrackingProgress()
    {
        SaveCurrentProgress(true);
        StopTrackingProgress();
    }

    /// <summary>재개 단계와 훈련 중 미정산 골드를 저장본에 반영하고 종료·일시정지·로비 이동 시에는 시각도 기록한다.</summary>
    private void SaveCurrentProgress(bool forceTime)
    {
        if (Instance != this || GameManager.Instance == null || !GameManager.Instance.IsGameInitialized)
        {
            return;
        }

        StatManager stats = StatManager.Instance;
        if (stats == null || !stats.IsReady)
        {
            SaveDiagnostics.Warn("스탯 복원이 완료되지 않아 진행 저장을 중단했습니다.");
            return;
        }

        StageManager stage = StageManager.Instance;
        BigDouble gold = GoldManager.Instance.CurrentGold;
        if (stage.IsTraining)
        {
            // 재접속 시 샌드백은 사라진다. 현재 지갑과 바닥 골드는 건드리지 않는다.
            gold += DropManager.Instance.PendingGold;
        }
        SaveData saveData = new SaveData()
        {
            currentStage = stage.ResumeStage,
            playerStatDatas = stats.GetPlayerStatSaveData(),
            spiritStatDatas = stats.GetSpiritStatSaveData(),
            lastSaveTime = DateTime.UtcNow.ToString("O"),
            skillDatas = SkillManager.Instance.GetSkillSaveData(),
            buffDatas = BuffManager.Instance.GetBuffSaveData(),
            artifactDatas = ArtifactManager.Instance.GetArtifactSaveData(),
            artifactProgressData = ArtifactProgressTracker.Instance.GetSaveData(),
            refinementLevel = RefinementManager.Instance.CurrentLevel,
            equippedSkillIDs = SkillLoadout.Instance.GetEquippedSkillIds()
        };

        saveData.SetGold(gold, _lastStandardGold);
        SaveSnapshot(saveData, forceTime);
    }

    /// <summary>로비에서 기존 이력에 기본 레벨의 초기 진행을 기록한다.</summary>
    public void ResetSaveData()
    {
        Debug.Log("[Reset] 초기화 버튼 호출 성공");
        if (GameManager.Instance != null && GameManager.Instance.IsGameInitialized)
        {
            Debug.LogWarning("데이터 초기화는 로비에서만 가능합니다.");
            return;
        }

        if (_pendingProgressSave != null)
        {
            StopCoroutine(_pendingProgressSave);
            _pendingProgressSave = null;
        }

        // 기존 저장 데이터의 Revision 및 저장 이력 확보
        LoadLocalSaveData();

        SaveData resetData = new SaveData()
        {
            currentStage = 1,
            currentScore = 0,
            lastSaveTime = DateTime.UtcNow.ToString("O")
        };

        SaveSnapshot(resetData, true);
    }

    /// <summary>
    /// 클라우드 업로드를 중단하고 로컬 저장 파일과 복구용 파일을 삭제한다.
    /// </summary>
    public void DeleteSave()
    {
        _cloudSaveService.DisableUploads();
        _localSaveService.DeleteSave();
        ClearSnapshot();
    }

    /// <summary>
    /// 이전 씬의 구독을 정리하고 스테이지 변경은 프레임 끝에, 계층 승리는 즉시 저장하도록 연결한다.
    /// </summary>
    public void StartTrackingProgress(StageManager stageManager)
    {
        if (stageManager == null || _trackedStageManager == stageManager)
        {
            return;
        }
        StopTrackingProgress();
        _trackedStageManager = stageManager;
        _lastObservedStage = stageManager.CurrentStage;
        stageManager.OnChangedStage += HandleStageChanged;
        stageManager.OnLayerCleared += SaveCurrentProgress;
        RequestProgressSave();
    }

    /// <summary>스테이지 변경과 계층 승리 구독을 해제하고 이전 씬의 예약 저장을 취소한다.</summary>
    private void StopTrackingProgress()
    {
        if (_trackedStageManager != null)
        {
            _trackedStageManager.OnChangedStage -= HandleStageChanged;
            _trackedStageManager.OnLayerCleared -= SaveCurrentProgress;
        }
        _trackedStageManager = null;
        if (_pendingProgressSave != null)
        {
            StopCoroutine(_pendingProgressSave);
            _pendingProgressSave = null;
        }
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
        if (_pendingProgressSave != null)
        {
            SaveDiagnostics.Count(SaveDiagnostics.Metric.Merged);
        }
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
    /// 저장 알림과 씬 진행 추적을 해제하고 싱글톤 참조를 정리한다.
    /// </summary>
    protected override void OnDestroy()
    {
        SaveDataChanges.Changed -= HandleSaveDataChanged;
        StopTrackingProgress();
        base.OnDestroy();
    }

    /// <summary>개발용 저장 측정 결과를 요청한 때 출력한다.</summary>
    [ContextMenu("Save/Print Diagnostics")]
    private void PrintSaveDiagnostics()
    {
        SaveDiagnostics.PrintReport();
    }

    /// <summary>개발용 저장 측정 횟수와 시간을 초기화한다.</summary>
    [ContextMenu("Save/Reset Diagnostics")]
    private void ResetSaveDiagnostics()
    {
        SaveDiagnostics.Reset();
    }

    /// <summary>
    /// 본 저장 파일이 존재하는지 반환한다.
    /// </summary>
    public bool HasSaveData()
    {
        return _localSaveService.HasSaveData();
    }
}

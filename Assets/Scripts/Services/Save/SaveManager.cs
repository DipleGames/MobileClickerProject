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
    private CloudSaveRecovery _recovery; // 네트워크 복구 시 저장을 다시 비교하는 서비스
    private SaveProfileService _profiles; // 계정별 백업과 기존 공용 저장 연결을 담당하는 서비스
    private StageManager _trackedStageManager; // 진행 이벤트를 구독한 게임의 스테이지 매니저
    private int _lastObservedStage; // 마지막으로 확인한 스테이지
    private Coroutine _pendingProgressSave; // 현재 프레임 종료 후 진행을 저장하는 코루틴
    private long _saveRevision; // 마지막으로 로컬에 기록한 Revision이다.
    private readonly List<string> _ancestors = new(); // 가장 최근 저장 이력을 게임 상태와 분리해 보관한다.
    private string _lastContentHash; // 마지막으로 로컬에 기록한 진행 해시다.
    private double _lastStandardGold; // 잔액이 그대로일 때 이전 저장본의 double 값을 보존한다.
    private int _lastAttendanceDay; // 로비에서 확정한 수령일을 전투 저장에도 보존한다.
    private int _attendanceClaimedDays; // 첫 요일별 수령 전까지 구버전 출석 기록을 보존한다.
    private int _attendanceWeekMask; // 로비에서 확정한 월~일 수령 기록을 전투 저장에 유지한다.
    private readonly List<int> _claimedMailIds = new(); // 로비에서 수령한 우편 기록을 전투 저장에 유지한다.

    public LocalSaveService LocalSaveService => _localSaveService;
    public CloudSaveService CloudSaveService => _cloudSaveService;
    public SaveProfileService Profiles => _profiles;
    public string PlayerId { get; private set; }
    public event Action LobbySyncRequested; // 로비가 활성화된 동안 재접속 시 저장 선택을 다시 요청한다.
    public event Action<SaveData> LobbyProgressSaved; // 로비에서 보상 수령이나 초기화를 기록한 뒤 화면을 갱신한다.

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
    /// 계정별 저장 서비스를 준비하고 씬 이동 후에도 연결 상태 확인을 유지한다.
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
        _recovery = new CloudSaveRecovery(_cloudSaveService);
        SaveDataChanges.Changed += HandleSaveDataChanged;
        StartCoroutine(MonitorConnectionRoutine());
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 로비에서 확인한 계정의 백업을 선택하고 다른 계정의 요청을 무효화한다.
    /// </summary>
    public void SelectProfile(string playerId)
    {
        _recovery.CancelRead();
        PlayerId = playerId;
        _localSaveService = _profiles.Open(playerId);
        savePath = _localSaveService.SavePath;
        _cloudSaveService.BindAccount(playerId, savePath);
        ClearSnapshot();
    }

    /// <summary>프로필을 바꾸거나 삭제할 때 이전 계정의 진행 이력과 잔액, 출석과 우편 수령 기록을 비운다.</summary>
    private void ClearSnapshot()
    {
        _lastContentHash = null;
        _lastStandardGold = 0;
        _lastAttendanceDay = 0;
        _attendanceClaimedDays = 0;
        _attendanceWeekMask = 0;
        _claimedMailIds.Clear();
        _saveRevision = 0;
        _ancestors.Clear();
    }

    /// <summary>마지막으로 복원하거나 기록한 진행의 이력과 금액, 출석과 우편 수령 기록을 다음 저장의 기준으로 삼는다.</summary>
    private void RememberSnapshot(SaveData data, string hash)
    {
        _lastContentHash = hash;
        _lastStandardGold = data.currentScoreExponent == 0 ? data.currentScore : 0;
        _lastAttendanceDay = data.lastAttendanceDay;
        _attendanceClaimedDays = data.attendanceClaimedDays;
        _attendanceWeekMask = data.attendanceWeekMask;
        _claimedMailIds.Clear();
        _claimedMailIds.AddRange(data.claimedMailIds);
        _saveRevision = data.saveRevision;
        _ancestors.Clear();
        if (data.saveAncestors != null)
        {
            _ancestors.AddRange(data.saveAncestors);
        }
    }

    /// <summary>실시간으로 2초마다 연결 변화를 살피고, 30초에 한 번 변경된 접수 기록만 쓴다.</summary>
    private IEnumerator MonitorConnectionRoutine()
    {
        var interval = new WaitForSecondsRealtime(2f);
        float nextFlush = Time.realtimeSinceStartup + 30f;
        while (true)
        {
            yield return interval;
            CheckConnection(false);
            if (Time.realtimeSinceStartup >= nextFlush)
            {
                _cloudSaveService.FlushReceipt();
                nextFlush = Time.realtimeSinceStartup + 30f;
            }
        }
    }

    /// <summary>로그인한 계정에 한해 게임 중에는 선택한 프로필로, 로비에서는 기존 선택 절차로 재연결을 처리한다.</summary>
    private void CheckConnection(bool resumed)
    {
        if (string.IsNullOrEmpty(PlayerId))
        {
            return;
        }

        bool connected = Application.internetReachability != NetworkReachability.NotReachable;
        LocalSaveService playingProfile = _trackedStageManager != null ? _localSaveService : null;
        _recovery.CheckConnection(Time.realtimeSinceStartup, connected, resumed, playingProfile, LobbySyncRequested);
    }

    /// <summary>
    /// 게임 종료 시 진행과 마지막 클라우드 접수 기록을 보존한다.
    /// </summary>
    private void OnApplicationQuit()
    {
        SaveCurrentProgress(true);
        _cloudSaveService?.FlushReceipt();
    }

    /// <summary>
    /// 백그라운드 전환 직전 저장하고 복귀하면 미전송 진행의 재조회를 요청한다.
    /// </summary>
    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            SaveCurrentProgress(true);
            _cloudSaveService?.FlushReceipt();
        }
        else if (_recovery != null)
        {
            CheckConnection(true);
        }
    }

    /// <summary>
    /// 변경된 진행을 로컬에 기록한 뒤 클라우드 저장을 요청한다.
    /// </summary>
    public void Save(SaveData saveData)
    {
        TrySaveSnapshot(saveData, false);
    }

    /// <summary>
    /// 변경된 진행을 로컬에 기록했을 때만 같은 원문을 전송하고 성공을 반환한다. 수명 주기 저장은 시각도 갱신한다.
    /// </summary>
    private bool TrySaveSnapshot(SaveData data, bool forceTime)
    {
        if (!SaveDataComparison.IsValid(data))
        {
            SaveDiagnostics.Warn("유효하지 않은 진행의 저장을 중단했습니다.");
            return false;
        }
        string hash = SaveDataComparison.GetContentHash(data);
        bool changed = hash != _lastContentHash;
        if (!changed && !forceTime)
        {
            return false;
        }
        data.saveRevision = _saveRevision;
        data.saveAncestors = new List<string>(_ancestors.Count + 1);
        data.saveAncestors.AddRange(_ancestors);
        if (changed)
        {
            if (_saveRevision == long.MaxValue)
            {
                SaveDiagnostics.Warn("저장 Revision의 허용 범위를 초과했습니다.");
                return false;
            }
            data.saveRevision = _saveRevision + 1;
            if (_lastContentHash != null)
            {
                data.saveAncestors.Add(_saveRevision.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + _lastContentHash);
            }
            TrimSaveHistory(data.saveAncestors);
        }
        string json = SaveDataComparison.Serialize(data);
        try
        {
            _localSaveService.SaveJson(json);
            RememberSnapshot(data, hash);
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"로컬 백업 저장 실패: {exception}");
            return false;
        }
        _cloudSaveService.RequestSnapshot(json, data, hash);
        return true;
    }

    /// <summary>로비 저장을 다시 읽고 보상과 수령 기록을 한 번에 쓴다. 복귀 보상 기본 지급 시에만 기준 시각을 갱신한다.</summary>
    internal bool TrySaveLobbyReward(Func<SaveData, bool> applyReward)
    {
        if (_trackedStageManager != null || _cloudSaveService.RequiresLobby)
        {
            return false;
        }

        SaveData data;
        try
        {
            data = LoadLocalSaveData();
        }
        catch (Exception exception)
        {
            SaveDiagnostics.Warn($"로비 보상 수령 전 저장 읽기 실패: {exception.Message}");
            return false;
        }

        if (string.IsNullOrEmpty(data.lastSaveTime))
        {
            // 첫 전투 전에 보상을 받은 신규 프로필만 최초 저장 시각을 만든다.
            data.currentStage = 1;
            data.lastSaveTime = DateTime.UtcNow.ToString("O");
            ClearSnapshot();
        }

        if (!applyReward(data) || !TrySaveSnapshot(data, false))
        {
            return false;
        }

        LobbyProgressSaved?.Invoke(data);
        return true;
    }

    /// <summary>전송 중 저장이 여러 번 발생해도 시작점, 확인한 원본과 전송 중인 이력을 보존한다.</summary>
    private void TrimSaveHistory(List<string> history)
    {
        if (history.Count <= 128)
        {
            return;
        }

        int index = 1;
        while (index < history.Count - 1 &&
            (history[index] == _cloudSaveService.BaseHistoryKey || history[index] == _cloudSaveService.UploadHistoryKey))
        {
            index++;
        }
        history.RemoveAt(index);
    }

    /// <summary>
    /// 본 저장 파일과 복구 후보를 검사하고 필요한 경우 복구한다.
    /// </summary>
    public void RecoverSaveFile()
    {
        _localSaveService.RecoverSaveFile();
    }

    /// <summary>
    /// 로컬 진행과 이력을 복원하고 구형 저장을 교체할 때만 변환본을 직렬화한다.
    /// </summary>
    public SaveData LoadLocalSaveData()
    {
        SaveData data = _localSaveService.Load();
        if (data.wasMigrated)
        {
            string json = SaveDataMigration.SerializeForReplacement(data);
            _localSaveService.Archive();
            _localSaveService.SaveJson(json);
            data.wasMigrated = false;
        }
        RememberSnapshot(data, SaveDataComparison.GetContentHash(data));
        return data;
    }

    /// <summary>
    /// 초기화가 끝난 게임 상태를 만들어 로컬 및 클라우드 저장 서비스에 전달한다.
    /// </summary>
    public void SaveCurrentProgress()
    {
        SaveCurrentProgress(false);
    }

    /// <summary>로비로 나가는 시각과 접수 기록을 남긴 뒤 현재 씬의 진행 추적을 끝낸다.</summary>
    public void SaveAndStopTrackingProgress()
    {
        SaveCurrentProgress(true);
        _cloudSaveService.FlushReceipt();
        StopTrackingProgress();
    }

    /// <summary>재개 단계, 미정산 골드, 인벤토리와 출석·우편 기록을 함께 저장하고 종료·일시정지·로비 이동 시에는 시각도 기록한다.</summary>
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
            itemDatas = GameManager.Instance.Inventory.GetSaveData(),
            lastAttendanceDay = _lastAttendanceDay,
            attendanceClaimedDays = _attendanceClaimedDays,
            attendanceWeekMask = _attendanceWeekMask,
            claimedMailIds = new List<int>(_claimedMailIds),
            equippedSkillIDs = SkillLoadout.Instance.GetEquippedSkillIds()
        };

        saveData.SetGold(gold, _lastStandardGold);
        TrySaveSnapshot(saveData, forceTime);
    }

    /// <summary>진행 초기화 후에도 같은 프로필의 우편은 다시 지급하지 않고 로비 화면을 갱신한다.</summary>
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
            claimedMailIds = new List<int>(_claimedMailIds),
            lastSaveTime = DateTime.UtcNow.ToString("O")
        };

        if (TrySaveSnapshot(resetData, true))
        {
            LobbyProgressSaved?.Invoke(resetData);
        }
    }

    /// <summary>
    /// 진행 중인 재조회와 전송을 중단하고 선택한 프로필의 로컬 저장과 접수 기록을 삭제한다.
    /// </summary>
    public void DeleteSave()
    {
        _recovery.CancelRead();
        _cloudSaveService.BindAccount(null, savePath);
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

    /// <summary>스테이지 구독을 해제하고 이전 게임에 속한 재조회와 예약 저장을 취소한다.</summary>
    private void StopTrackingProgress()
    {
        _recovery?.CancelRead();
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

using UnityEngine;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

/// <summary>
/// 로비 UI 요청을 게임 씬 이동, 랭킹과 정책 링크 기능에 연결한다.
/// </summary>
public sealed class LobbyController : MonoBehaviour
{
    [SerializeField] private LobbyView _lobbyView; // 버튼 이벤트를 전달하는 로비 화면
    [SerializeField] private AttendanceConfig _attendanceConfig; // 원격 보상표가 없거나 유효하지 않을 때 사용할 기본 보상표다.
    [SerializeField] private AttendancePopup _attendancePopup; // 현재 프로필의 출석 알림과 수령 화면이다.
    [SerializeField] private InboxPopup _inboxPopup; // 현재 프로필의 우편 보상과 수령 내역이다.
    [SerializeField] private NoticePopup _noticePopup; // 보상과 분리해 전체 공지 목록과 본문을 표시한다.
    [SerializeField] private LobbyProgress _progress; // 선택한 진행의 용사 능력치와 유물 효과다.
    [SerializeField] private OfflineRewardPopup _offlineRewardPopup; // 정산한 복귀 보상과 광고 추가 보상 창이다.
    private double _enteredRealtime; // 시간 확인 전 로비 대기를 보상에 포함하지 않도록 진입한 실행 초를 기억한다.
    private System.DateTimeOffset? _enteredAt; // 서버 UTC가 준비된 뒤 한 번만 확정할 로비 진입 시각이다.
    private bool _startAfterReward; // 저장 확인 중 예약한 입장을 보상 확인 후 이어간다.
    private bool _syncAfterReward; // 광고 중 재연결된 경우 창을 닫은 후 저장본을 비교한다.
    private bool _manualLoginPending; // 로그인 중 게스트 저장을 다시 연결하지 않도록 한다.
    [SerializeField] private string _gameSceneName = "GameScene"; // 게임 시작 버튼이 열 씬 이름
    private bool _isStarting; // 준비 중 한 번만 받을 전투 시작 요청
    private LobbyCloudSaveFlow _cloudSaveFlow; // 현재 로그인 계정의 저장 선택 결과
    private Coroutine _preparation; // 로비에서 시작한 조회가 끝날 때까지 중복 실행을 막는다.
    private AttendanceRewardTable _attendanceRewards; // 계정별 진행 기록과 분리된 오늘의 월~일 보상표다.
    private Coroutine _inboxLoading; // 공지와 우편함을 다시 열거나 로비를 떠나면 이전 응답을 무시한다.
    private Coroutine _rewardLoading; // 날짜가 바뀌거나 로비를 떠나면 이전 응답의 적용을 취소한다.

    /// <summary>
    /// 로비 진입 시점을 기록하고 시간 확인, 인증, 복귀 보상, 출석과 소식 갱신을 연결한다.
    /// </summary>
    private void OnEnable()
    {
        if (_lobbyView == null)
        {
            _lobbyView = GetComponent<LobbyView>();
        }

        if (_lobbyView == null)
        {
            Debug.LogError("LobbyController에 LobbyView가 연결되지 않았습니다.");
            return;
        }

        _enteredRealtime = GameTimeService.Realtime;
        _enteredAt = null;
        GameTimeService.FirstSynchronized += HandleTimeSynchronized;
        _offlineRewardPopup.Closed += HandleOfflineRewardClosed;
        LoadLobbySettings();
        _lobbyView.StartGameRequested += HandleStartGameRequested;
        _lobbyView.AdPrivacyOptionsRequested += HandleAdPrivacyOptionsRequested;
        AdConsentService.StateChanged += UpdateAdPrivacyOptionsUI;
        UpdateAdPrivacyOptionsUI();
        _lobbyView.LeaderboardRequested += HandleLeaderboardRequested;
        _lobbyView.PrivacyPolicyRequested += HandlePrivacyPolicyRequested;
        _lobbyView.ManualAuthenticationRequested += HandleManualAuthenticationRequested;
        GooglePlayManager.Instance.OnAuthenticationChanged += HandleAuthenticationChanged;
        SaveManager.Instance.CloudSaveService.OnStatusChanged += HandleCloudSaveStatusChanged;
        SaveManager.Instance.LobbySyncRequested += HandleLobbySyncRequested;
        SaveManager.Instance.LobbyProgressSaved += HandleLobbyProgressSaved;
        _attendancePopup.ClaimRequested += HandleClaimRequested;
        _attendancePopup.DateChanged += HandleAttendanceDateChanged;
        _inboxPopup.RefreshRequested += RefreshInbox;
        _inboxPopup.ClaimRequested += LoadInbox;
        _noticePopup.RefreshRequested += RefreshInbox;
        _lobbyView.SetCloudSaveStatus(SaveManager.Instance.CloudSaveService.StatusMessage);
        HandleAuthenticationChanged(GooglePlayManager.Instance.IsAuthenticated);
    }

    /// <summary>
    /// 로비를 떠날 때 프로필과 보상 화면을 잠그고 시각 확인, 자정 갱신 및 화면 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        GameTimeService.FirstSynchronized -= HandleTimeSynchronized;
        if (_offlineRewardPopup != null)
        {
            _offlineRewardPopup.Closed -= HandleOfflineRewardClosed;
            _offlineRewardPopup.Dismiss();
        }
        _manualLoginPending = false;
        _syncAfterReward = false;
        if (_rewardLoading != null)
        {
            StopCoroutine(_rewardLoading);
            _rewardLoading = null;
        }
        if (_inboxLoading != null)
        {
            StopCoroutine(_inboxLoading);
            _inboxLoading = null;
        }
        if (_inboxPopup != null)
        {
            _inboxPopup.RefreshRequested -= RefreshInbox;
            _inboxPopup.ClaimRequested -= LoadInbox;
            _inboxPopup.SetProfile(null);
        }
        if (_noticePopup != null)
        {
            _noticePopup.RefreshRequested -= RefreshInbox;
            _noticePopup.SetAvailable(false);
        }
        CancelPreparation();
        AdConsentService.StateChanged -= UpdateAdPrivacyOptionsUI;
        if (_lobbyView == null)
        {
            return;
        }

        _lobbyView.SetProfileProgress(null, null);
        _lobbyView.StartGameRequested -= HandleStartGameRequested;
        _lobbyView.AdPrivacyOptionsRequested -= HandleAdPrivacyOptionsRequested;
        _lobbyView.LeaderboardRequested -= HandleLeaderboardRequested;
        _lobbyView.PrivacyPolicyRequested -= HandlePrivacyPolicyRequested;
        _lobbyView.ManualAuthenticationRequested -= HandleManualAuthenticationRequested;
        if (_attendancePopup != null)
        {
            _attendancePopup.ClaimRequested -= HandleClaimRequested;
            _attendancePopup.DateChanged -= HandleAttendanceDateChanged;
        }
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.CloudSaveService.OnStatusChanged -= HandleCloudSaveStatusChanged;
            SaveManager.Instance.LobbySyncRequested -= HandleLobbySyncRequested;
            SaveManager.Instance.LobbyProgressSaved -= HandleLobbyProgressSaved;
        }
        if (GooglePlayManager.Instance != null)
        {
            GooglePlayManager.Instance.OnAuthenticationChanged -= HandleAuthenticationChanged;
            GooglePlayManager.Instance.OnManualAuthenticationCompleted -= HandleManualAuthenticationCompleted;
        }
    }

    /// <summary>동의 상태에 맞춰 광고 개인정보 설정 진입점을 갱신한다.</summary>
    private void UpdateAdPrivacyOptionsUI()
    {
        _lobbyView.SetAdPrivacyOptionsAvailable(AdConsentService.IsPrivacyOptionsRequired, AdConsentService.CanShowPrivacyOptions);
    }

    /// <summary>정책 링크와 별도로 UMP 개인정보 설정 폼을 연다.</summary>
    private void HandleAdPrivacyOptionsRequested()
    {
        AdConsentService.ShowPrivacyOptions();
    }

    /// <summary>준비된 계정은 바로 입장하고, 조회 중이면 현재 요청을 이어서 기다린다.</summary>
    private void HandleStartGameRequested()
    {
        if (_isStarting || _manualLoginPending || _offlineRewardPopup.IsOpen)
        {
            return;
        }
        if (_cloudSaveFlow != null && _cloudSaveFlow.HasAccountChanged)
        {
            CancelPreparation();
        }

        if (_preparation == null && _cloudSaveFlow != null && _cloudSaveFlow.IsReady &&
            !SaveManager.Instance.CloudSaveService.RequiresLobby)
        {
            StartPreparedGame();
            return;
        }

        _isStarting = true;
        _lobbyView.SetBusy(true);
        _lobbyView.ShowFeedbackMessage("저장된 진행을 확인하고 있습니다.");
        PrepareSaveData();
    }

    /// <summary>연결이 복구된 로비에서는 플레이 중 보류했던 진행도 기존 선택 절차로 비교한다.</summary>
    private void HandleLobbySyncRequested()
    {
        if (_offlineRewardPopup.IsOpen)
        {
            _syncAfterReward = true;
            return;
        }
        if (_preparation == null && !_isStarting)
        {
            PrepareSaveData();
        }
    }

    /// <summary>저장본을 비교하는 동안 로비 보상을 잠그고 로그인과 전투 시작이 같은 조회를 사용하게 한다.</summary>
    private void PrepareSaveData()
    {
        if (_preparation != null)
        {
            return;
        }

        SetLobbyProfile(null);
        GooglePlayManager google = GooglePlayManager.Instance;
        _cloudSaveFlow = new LobbyCloudSaveFlow(_lobbyView, SaveManager.Instance,
            google.GetAuthenticatedPlayerId, () => google.IsAuthenticationComplete);
        _preparation = StartCoroutine(PrepareSaveDataRoutine());
    }

    /// <summary>저장 확인 후 복귀 보상을 먼저 정산하고 이미 요청한 전투는 확인 창을 닫은 뒤 시작한다.</summary>
    private IEnumerator PrepareSaveDataRoutine()
    {
        // 모든 로비 화면의 Awake가 끝난 후에만 저장 선택 창을 열 수 있다.
        yield return null;
        yield return _cloudSaveFlow.PrepareSaveDataRoutine(() => _isStarting);
        _preparation = null;

        if (_cloudSaveFlow.HasAccountChanged)
        {
            CancelPreparation();
            _lobbyView.ShowFeedbackMessage("로그인 계정이 변경되었습니다. 다시 시작해주세요.");
            yield break;
        }

        bool requested = _isStarting && _cloudSaveFlow.IsReady;
        _isStarting = false;
        _lobbyView.SetBusy(false);
        if (!RefreshLobbyProfile() || !requested)
        {
            yield break;
        }
        if (_offlineRewardPopup.IsOpen)
        {
            _startAfterReward = true;
            yield break;
        }
        StartPreparedGame();
    }

    /// <summary>로비 진입 또는 날짜 변경 시 출석 기본표를 준비하고 공지와 우편 목록도 함께 요청한다.</summary>
    private void LoadLobbySettings()
    {
        if (_rewardLoading != null)
        {
            StopCoroutine(_rewardLoading);
        }
        _attendanceRewards = new AttendanceRewardTable(_attendanceConfig);
        Task<string> request = RemoteConfigManager.FetchJsonAsync(AttendanceRewardTable.RemoteKey);
        _rewardLoading = StartCoroutine(ApplyAttendanceRewardsRoutine(request));
        LoadInbox(null);
    }

    /// <summary>한국 자정이 지나면 예약된 보상표를 다시 요청하고 선택된 프로필의 새 요일을 표시한다.</summary>
    private void HandleAttendanceDateChanged()
    {
        LoadLobbySettings();
        RefreshLobbyProfile();
    }

    /// <summary>수령 전에 본 보상이 바뀌지 않도록 열린 팝업이 닫힌 뒤에만 원격 보상표를 적용한다.</summary>
    private IEnumerator ApplyAttendanceRewardsRoutine(Task<string> request)
    {
        yield return new WaitUntil(() => request.IsCompleted);
        if (request.Status != TaskStatus.RanToCompletion || request.Result == null)
        {
            _rewardLoading = null;
            yield break;
        }
        if (_attendancePopup.IsOpen)
        {
            yield return new WaitUntil(() => !_attendancePopup.IsOpen);
        }

        _rewardLoading = null;
        if (!_attendanceRewards.TryApplyJson(request.Result, out string error))
        {
            Debug.LogWarning($"기본 출석 보상표를 유지합니다. {error}");
            yield break;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"출석 보상표 적용 완료 ({AttendanceRewardTable.RemoteKey})");
#endif
    }

    /// <summary>게스트 인증 또는 로그인 계정의 저장 선택이 끝나고 같은 프로필이 유지되는지 확인한다.</summary>
    private bool IsLobbyProfileReady()
    {
        GooglePlayManager google = GooglePlayManager.Instance;
        SaveManager saves = SaveManager.Instance;
        bool confirmedBackup = _cloudSaveFlow != null && _cloudSaveFlow.IsReady && !_cloudSaveFlow.HasAccountChanged;
        if (_isStarting || _manualLoginPending || _preparation != null || saves.CloudSaveService.RequiresLobby ||
            (!google.IsAuthenticationComplete && !confirmedBackup))
        {
            return false;
        }

        string playerId = google.GetAuthenticatedPlayerId();
        if (!google.IsAuthenticated)
        {
            return string.IsNullOrEmpty(playerId) && string.IsNullOrEmpty(saves.PlayerId);
        }

        return !string.IsNullOrEmpty(playerId) && playerId == saves.PlayerId && confirmedBackup;
    }

    /// <summary>시간 확인이 저장 선택보다 늦게 끝난 경우 현재 프로필의 복귀 보상과 출석을 다시 계산한다.</summary>
    private void HandleTimeSynchronized()
    {
        if (IsLobbyProfileReady() && !_offlineRewardPopup.IsOpen)
        {
            RefreshLobbyProfile();
        }
    }

    /// <summary>확인된 시각으로만 복귀 보상을 정산하고 시간 대기 중에도 선택한 프로필의 전투 입장을 허용한다.</summary>
    private bool RefreshLobbyProfile()
    {
        SaveManager saves = SaveManager.Instance;
        if (!IsLobbyProfileReady())
        {
            SetLobbyProfile(null);
            return false;
        }
        if (!saves.LocalSaveService.TryLoad(out SaveData data))
        {
            CancelPreparation();
            SetLobbyProfile(null);
            _lobbyView.ShowFeedbackMessage("진행을 읽지 못했습니다. 저장 상태를 확인해 주세요.");
            return false;
        }

        data ??= new SaveData();
        SetLobbyProfile(data);
        if (!GameTimeService.IsSynchronized)
        {
            return true;
        }

        _enteredAt ??= GameTimeService.GetUtcAt(_enteredRealtime);
        var reward = _progress.CalculateOfflineReward(data, _enteredAt.Value);
        if (reward.Gold <= 0 || data.Gold + reward.Gold == data.Gold || _offlineRewardPopup.IsOpen)
        {
            return true;
        }

        string playerId = saves.PlayerId;
        var claim = new OfflineRewardClaim(data, _enteredAt.Value, reward.Gold);
        if (!saves.TrySaveLobbyReward(claim.TryApplyReward))
        {
            // 이전 준비 결과로 바로 입장하면 저장에 실패한 보상을 건너뛰므로 재조회를 요청한다.
            CancelPreparation();
            _lobbyView.ShowFeedbackMessage("복귀 보상을 저장하지 못했습니다. 다시 시도해 주세요.");
            return false;
        }

        // 저장 성공 이벤트가 잔액과 프로필을 갱신한 뒤에만 보상 창을 연다.
        _lobbyView.HideFeedbackMessage();
        _offlineRewardPopup.Show(reward.Gold, reward.Duration, () =>
            IsLobbyProfileReady() && saves.PlayerId == playerId && saves.TrySaveLobbyReward(claim.TryApplyBonus));
        return true;
    }

    /// <summary>복귀 보상 처리 중 보류한 재연결과 전투 시작 요청을 이어간다.</summary>
    private void HandleOfflineRewardClosed()
    {
        bool start = _startAfterReward;
        _startAfterReward = false;
        if (_syncAfterReward)
        {
            _syncAfterReward = false;
            PrepareSaveData();
        }
        if (start)
        {
            HandleStartGameRequested();
        }
    }

    /// <summary>선택된 진행을 모든 로비 팝업에 전달하고 인증과 저장 선택 중에는 함께 잠근다.</summary>
    private void SetLobbyProfile(SaveData data)
    {
        if (data != null)
        {
            _progress.Restore(data);
        }
        else
        {
            _startAfterReward = false;
            _syncAfterReward = false;
            if (_offlineRewardPopup.IsOpen)
            {
                _offlineRewardPopup.Dismiss();
            }
        }
        _lobbyView.SetProfileProgress(data, _progress);
        _attendancePopup.SetAttendance(data == null ? null : new DailyAttendance(data, _attendanceRewards));
        _inboxPopup.SetProfile(data);
        _noticePopup.SetAvailable(data != null);
    }

    /// <summary>우편함과 공지사항 중 어느 창을 열어도 한 요청으로 두 목록을 갱신한다.</summary>
    private void RefreshInbox()
    {
        LoadInbox(null);
    }

    /// <summary>로비 진입, 팝업 열기와 우편 수령 시 마지막 요청의 응답만 적용한다.</summary>
    private void LoadInbox(MailClaim claim)
    {
        if (_inboxLoading != null)
        {
            StopCoroutine(_inboxLoading);
        }
        _inboxPopup.BeginLoading();
        _noticePopup.BeginLoading();
        _inboxLoading = StartCoroutine(LoadInboxRoutine(claim));
    }

    /// <summary>최신 목록을 각각 표시하고 요청한 우편이 여전히 게시 중일 때만 현재 프로필에 지급한다.</summary>
    private IEnumerator LoadInboxRoutine(MailClaim claim)
    {
        Task<InboxConfig> request = InboxConfig.FetchAsync();
        yield return new WaitUntil(() => request.IsCompleted);
        _inboxLoading = null;
        InboxConfig config = request.Status == TaskStatus.RanToCompletion ? request.Result : null;
        _inboxPopup.SetMessages(config?.Mails, config == null);
        _noticePopup.SetMessages(config?.Notices, config == null);
        if (config == null || claim == null || !_inboxPopup.IsOpen)
        {
            yield break;
        }
        if (!claim.IsPublished(config.Mails))
        {
            _lobbyView.ShowFeedbackMessage("우편이 변경되었거나 종료되었습니다. 다시 확인해 주세요.");
            yield break;
        }
        if (!IsLobbyProfileReady() || !SaveManager.Instance.TrySaveLobbyReward(claim.TryApplyRewards))
        {
            RefreshLobbyProfile();
            _lobbyView.ShowFeedbackMessage("우편을 받지 못했습니다. 보유량과 저장 상태를 확인해 주세요.");
            yield break;
        }
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>수령 직전에 계정과 날짜를 확인하고 로컬 저장에 성공한 뒤에만 보상음을 재생한다.</summary>
    private void HandleClaimRequested(DailyAttendance attendance)
    {
        if (IsLobbyProfileReady() && SaveManager.Instance.TrySaveLobbyReward(attendance.TryApplyReward))
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
            return;
        }

        _attendancePopup.Close();
        if (!attendance.IsCurrentDate)
        {
            HandleAttendanceDateChanged();
            return;
        }
        RefreshLobbyProfile();
        _lobbyView.ShowFeedbackMessage("출석 보상을 저장하지 못했습니다. 저장 상태를 확인해주세요.");
    }

    /// <summary>수령과 초기화 직후 저장된 진행으로 프로필과 보상 화면을 함께 갱신한다.</summary>
    private void HandleLobbyProgressSaved(SaveData data)
    {
        SetLobbyProfile(IsLobbyProfileReady() ? data : null);
    }

    /// <summary>입장 직전까지 같은 계정인지 확인하고 로비에서 복귀 정산 기회가 있었는지 기록한 뒤 전투로 이동한다.</summary>
    private void StartPreparedGame()
    {
        if (_cloudSaveFlow.TryStartGame())
        {
            SaveManager.Instance.RecordLobbyExit(_enteredAt.HasValue);
            _isStarting = true;
            _lobbyView.SetBusy(true);
            SceneManager.LoadScene(_gameSceneName);
            return;
        }

        CancelPreparation();
        _lobbyView.ShowFeedbackMessage("저장 상태를 다시 확인한 후 시작해주세요.");
    }

    /// <summary>이전 계정의 선택 창과 입장 예약을 해제한다. 완료된 계정의 업로드는 유지한다.</summary>
    private void CancelPreparation()
    {
        if (_preparation != null)
        {
            StopCoroutine(_preparation);
            _preparation = null;
        }
        _startAfterReward = false;
        _cloudSaveFlow?.Cancel();
        _cloudSaveFlow = null;
        _isStarting = false;
        if (_lobbyView != null)
        {
            _lobbyView.SetBusy(false);
        }
    }

    /// <summary>
    /// 인증된 경우 랭킹을 열고, 인증 전이면 안내 메시지를 표시한다.
    /// </summary>
    private void HandleLeaderboardRequested()
    {
        GooglePlayManager googlePlayManager = GooglePlayManager.Instance;
        if (googlePlayManager == null || !googlePlayManager.IsAuthenticated)
        {
            _lobbyView.ShowFeedbackMessage("Google Play Games 연결 후 다시 눌러주세요.");
            return;
        }

        googlePlayManager.ShowHighestStageLeaderboard();
    }

    /// <summary>
    /// 개인정보 처리방침 링크 열기를 요청한다.
    /// </summary>
    private void HandlePrivacyPolicyRequested()
    {
        PrivacyPolicyService.Open();
    }

    /// <summary>
    /// 인증 계정이 바뀌면 이전 출석·우편과 저장 선택을 비우고 게스트 또는 로그인 계정의 진행을 준비한다.
    /// </summary>
    private void HandleAuthenticationChanged(bool isAuthenticated)
    {
        GooglePlayManager manager = GooglePlayManager.Instance;
        SetLobbyProfile(null);
        if (_cloudSaveFlow != null && _cloudSaveFlow.HasAccountChanged)
        {
            CancelPreparation();
        }

        UpdateAuthenticationUI(isAuthenticated, manager != null && manager.IsAuthenticationComplete);
        if (isAuthenticated && manager != null && manager.IsAuthenticationComplete &&
            !string.IsNullOrEmpty(manager.GetAuthenticatedPlayerId()) && _cloudSaveFlow == null)
        {
            PrepareSaveData();
            return;
        }
        if (!isAuthenticated && manager.IsAuthenticationComplete && !string.IsNullOrEmpty(SaveManager.Instance.PlayerId))
        {
            SaveManager.Instance.SelectProfile(null);
        }
        RefreshLobbyProfile();
    }

    /// <summary>
    /// 저장 확인과 업로드 상태를 로비의 상태 문구에 전달한다.
    /// </summary>
    private void HandleCloudSaveStatusChanged(string message)
    {
        _lobbyView.SetCloudSaveStatus(message);
    }

    /// <summary>
    /// 인증 상태와 이름을 먼저 표시하고 잔액과 복귀 스테이지는 저장 선택이 끝날 때까지 비워 둔다.
    /// </summary>
    private void UpdateAuthenticationUI(bool isAuthenticated, bool isAuthenticationComplete)
    {
        _lobbyView.SetManualLoginAvailable(!isAuthenticated);
        if (!isAuthenticationComplete)
        {
            _lobbyView.SetAuthenticationStatus("Google Play Games 로그인 확인 중…");
            _lobbyView.SetProfileName("확인 중");
            return;
        }

        string name = isAuthenticated ? GooglePlayManager.Instance.GetAuthenticatedDisplayName() : "게스트";
        _lobbyView.SetProfileName(string.IsNullOrWhiteSpace(name) ? "Google Play Games 계정" : name);
        _lobbyView.SetAuthenticationStatus(isAuthenticated ? "Google Play Games 로그인됨" : "Google Play Games");
        if (!isAuthenticated)
        {
            _lobbyView.SetCloudSaveStatus("게스트 백업 사용 중");
        }
    }

    /// <summary>
    /// 수동 Google Play Games 로그인 중에는 이전 계정의 프로필 상세와 보상 화면을 잠근다.
    /// </summary>
    private void HandleManualAuthenticationRequested()
    {
        GooglePlayManager manager = GooglePlayManager.Instance;
        if (manager == null)
        {
            _lobbyView.ShowFeedbackMessage("Google Play Games 매니저를 찾을 수 없습니다.");
            return;
        }
        SetLobbyProfile(null);
        _manualLoginPending = true;
        _lobbyView.SetManualLoginBusy(true);
        _lobbyView.SetAuthenticationStatus("Google Play Games");
        _lobbyView.SetCloudSaveStatus("계정 확인 중…");
        manager.OnManualAuthenticationCompleted += HandleManualAuthenticationCompleted;
        manager.RequestManualAuthentication();
    }

    /// <summary>
    /// 수동 로그인 상태를 화면에 보여주고 로그인, 프로필과 보상 버튼을 갱신한다.
    /// </summary>
    private void HandleManualAuthenticationCompleted(string result, bool isAuthenticated)
    {
        GooglePlayManager manager = GooglePlayManager.Instance;
        if (manager != null)
        {
            manager.OnManualAuthenticationCompleted -= HandleManualAuthenticationCompleted;
        }
        _manualLoginPending = false;
        _lobbyView.SetManualLoginBusy(false);
        _lobbyView.SetManualLoginAvailable(!isAuthenticated);
        _lobbyView.SetAuthenticationStatus(isAuthenticated ? "Google Play Games 로그인됨" : "Google Play Games");
        if (!isAuthenticated)
        {
            _lobbyView.ShowManualLoginRetry();
        }
        RefreshLobbyProfile();
        _lobbyView.ShowFeedbackMessage($"Google Play Games {result}");
    }
}

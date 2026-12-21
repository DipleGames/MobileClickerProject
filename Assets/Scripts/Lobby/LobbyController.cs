using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

/// <summary>
/// 로비 UI 요청을 게임 씬 이동, 랭킹과 정책 링크 기능에 연결한다.
/// </summary>
public sealed class LobbyController : MonoBehaviour
{
    [SerializeField] private LobbyView _lobbyView; // 버튼 이벤트를 전달하는 로비 화면
    [SerializeField] private string _gameSceneName = "GameScene"; // 게임 시작 버튼이 열 씬 이름
    private bool _isStarting; // 준비 중 한 번만 받을 전투 시작 요청
    private LobbyCloudSaveFlow _cloudSaveFlow; // 현재 로그인 계정의 저장 선택 결과
    private Coroutine _preparation; // 로비에서 시작한 조회가 끝날 때까지 중복 실행을 막는다.

    /// <summary>
    /// 로비 이벤트를 연결하고 이미 인증을 마친 계정이면 저장본을 미리 확인한다.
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
        _lobbyView.SetCloudSaveStatus(SaveManager.Instance.CloudSaveService.StatusMessage);
        HandleAuthenticationChanged(GooglePlayManager.Instance.IsAuthenticated);
    }

    /// <summary>
    /// 로비를 떠날 때 진행 중인 조회와 화면 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        CancelPreparation();
        AdConsentService.StateChanged -= UpdateAdPrivacyOptionsUI;
        if (_lobbyView == null)
        {
            return;
        }

        _lobbyView.StartGameRequested -= HandleStartGameRequested;
        _lobbyView.AdPrivacyOptionsRequested -= HandleAdPrivacyOptionsRequested;
        _lobbyView.LeaderboardRequested -= HandleLeaderboardRequested;
        _lobbyView.PrivacyPolicyRequested -= HandlePrivacyPolicyRequested;
        _lobbyView.ManualAuthenticationRequested -= HandleManualAuthenticationRequested;
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.CloudSaveService.OnStatusChanged -= HandleCloudSaveStatusChanged;
            SaveManager.Instance.LobbySyncRequested -= HandleLobbySyncRequested;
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
        if (_isStarting)
        {
            return;
        }
        if (_cloudSaveFlow != null && _cloudSaveFlow.HasAccountChanged)
        {
            CancelPreparation();
        }

        _isStarting = true;
        _lobbyView.SetBusy(true);
        if (_preparation == null && _cloudSaveFlow != null && _cloudSaveFlow.IsReady &&
            !SaveManager.Instance.CloudSaveService.RequiresLobby)
        {
            StartPreparedGame();
            return;
        }

        _lobbyView.ShowFeedbackMessage("저장된 진행을 확인하고 있습니다.");
        PrepareSaveData();
    }

    /// <summary>연결이 복구된 로비에서는 플레이 중 보류했던 진행도 기존 선택 절차로 비교한다.</summary>
    private void HandleLobbySyncRequested()
    {
        if (_preparation == null && !_isStarting)
        {
            PrepareSaveData();
        }
    }

    /// <summary>로비 진입, 로그인과 전투 시작 요청이 하나의 저장 조회를 공유하게 한다.</summary>
    private void PrepareSaveData()
    {
        if (_preparation != null)
        {
            return;
        }

        GooglePlayManager google = GooglePlayManager.Instance;
        _cloudSaveFlow = new LobbyCloudSaveFlow(_lobbyView, SaveManager.Instance,
            google.GetAuthenticatedPlayerId, () => google.IsAuthenticationComplete);
        _preparation = StartCoroutine(PrepareSaveDataRoutine());
    }

    /// <summary>저장 확인이 끝났을 때 전투 시작 요청이 있으면 같은 결과로 바로 입장한다.</summary>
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

        if (_isStarting && _cloudSaveFlow.IsReady)
        {
            StartPreparedGame();
            yield break;
        }
        _isStarting = false;
        _lobbyView.SetBusy(false);
    }

    /// <summary>입장 직전까지 같은 계정의 진행이 유효할 때만 게임 씬을 연다.</summary>
    private void StartPreparedGame()
    {
        if (_cloudSaveFlow.TryStartGame())
        {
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
    /// 인증 계정이 바뀌면 이전 준비 결과를 버리고 새 계정의 진행을 조회한다.
    /// </summary>
    private void HandleAuthenticationChanged(bool isAuthenticated)
    {
        GooglePlayManager manager = GooglePlayManager.Instance;
        if (_cloudSaveFlow != null && _cloudSaveFlow.HasAccountChanged)
        {
            CancelPreparation();
        }

        UpdateAuthenticationUI(isAuthenticated, manager != null && manager.IsAuthenticationComplete);
        if (isAuthenticated && manager != null && manager.IsAuthenticationComplete &&
            !string.IsNullOrEmpty(manager.GetAuthenticatedPlayerId()) && _cloudSaveFlow == null)
        {
            PrepareSaveData();
        }
    }

    /// <summary>
    /// 저장 확인과 업로드 상태를 로비의 상태 문구에 전달한다.
    /// </summary>
    private void HandleCloudSaveStatusChanged(string message)
    {
        _lobbyView.SetCloudSaveStatus(message);
    }

    /// <summary>
    /// 인증 상태를 표시하고 계정 확인이 끝난 뒤 해당 프로필의 로컬 기록을 보여준다.
    /// </summary>
    private void UpdateAuthenticationUI(bool isAuthenticated, bool isAuthenticationComplete)
    {
        _lobbyView.SetManualLoginAvailable(!isAuthenticated);
        if (!isAuthenticationComplete)
        {
            _lobbyView.SetAuthenticationStatus("Google Play Games 로그인 확인 중…");
            _lobbyView.SetProfile("확인 중", null);
            return;
        }

        GooglePlayManager manager = GooglePlayManager.Instance;
        string playerId = isAuthenticated ? manager.GetAuthenticatedPlayerId() : null;
        string name = isAuthenticated ? manager.GetAuthenticatedDisplayName() : "게스트";
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "Google Play Games 계정";
        }

        // 인증 직후 ID가 아직 없으면 게스트 기록을 대신 노출하지 않는다.
        int? highestStage = isAuthenticated && string.IsNullOrEmpty(playerId)
            ? null
            : SaveManager.Instance.Profiles.Open(playerId).ReadHighestStage();

        _lobbyView.SetProfile(name, highestStage);
        _lobbyView.SetAuthenticationStatus(isAuthenticated ? "Google Play Games 로그인됨" : "Google Play Games 로그인 안 됨");
    }

    /// <summary>
    /// 사용자가 요청한 수동 Google Play Games 로그인을 시작한다.
    /// </summary>
    private void HandleManualAuthenticationRequested()
    {
        GooglePlayManager manager = GooglePlayManager.Instance;
        if (manager == null)
        {
            _lobbyView.ShowFeedbackMessage("Google Play Games 매니저를 찾을 수 없습니다.");
            return;
        }
        _lobbyView.SetManualLoginBusy(true);
        _lobbyView.SetAuthenticationStatus("Google Play Games 수동 로그인 진행 중…");
        manager.OnManualAuthenticationCompleted += HandleManualAuthenticationCompleted;
        manager.RequestManualAuthentication();
    }

    /// <summary>
    /// 수동 로그인 상태를 화면에 보여주고 성공 여부에 맞춰 버튼을 갱신한다.
    /// </summary>
    private void HandleManualAuthenticationCompleted(string result, bool isAuthenticated)
    {
        GooglePlayManager manager = GooglePlayManager.Instance;
        if (manager != null)
        {
            manager.OnManualAuthenticationCompleted -= HandleManualAuthenticationCompleted;
        }
        _lobbyView.SetManualLoginBusy(false);
        _lobbyView.SetManualLoginAvailable(!isAuthenticated);
        _lobbyView.SetAuthenticationStatus(isAuthenticated
            ? "Google Play Games 로그인됨"
            : $"Google Play Games 로그인 안 됨 ({result})");
        _lobbyView.ShowFeedbackMessage($"Google Play Games {result}");
    }
}

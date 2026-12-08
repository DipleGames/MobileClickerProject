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
    private bool _isStarting; // 저장 확인 중 중복 시작 방지
    private LobbyCloudSaveFlow _cloudSaveFlow; // 게임 시작 전 저장 선택 흐름

    /// <summary>
    /// 로비 화면 이벤트를 기능에 연결한다.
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
        _lobbyView.SetCloudSaveStatus(SaveManager.Instance.CloudSaveService.StatusMessage);
        UpdateAuthenticationUI(GooglePlayManager.Instance.IsAuthenticated, GooglePlayManager.Instance.IsAuthenticationComplete);
    }

    /// <summary>
    /// 로비 화면 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _cloudSaveFlow?.Cancel();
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

    /// <summary>
    /// 저장 비교와 복원이 끝난 뒤 게임 씬 진입을 준비한다.
    /// </summary>
    private void HandleStartGameRequested()
    {
        if (_isStarting)
        {
            return;
        }
        StartCoroutine(StartGameAfterSavePreparationRoutine());
    }

    /// <summary>
    /// 클라우드 저장 선택이 끝날 때까지 기다리고 게임 씬을 연다.
    /// </summary>
    private IEnumerator StartGameAfterSavePreparationRoutine()
    {
        _isStarting = true;
        _lobbyView.SetBusy(true);
        SaveManager manager = SaveManager.Instance;
        if (manager == null || manager.LocalSaveService == null || manager.CloudSaveService == null)
        {
            _lobbyView.ShowFeedbackMessage("저장 서비스를 준비하지 못했습니다. 다시 시도해주세요.");
        }
        else
        {
            _cloudSaveFlow = new LobbyCloudSaveFlow(_lobbyView, manager,
                GooglePlayManager.Instance.GetAuthenticatedPlayerId, () => GooglePlayManager.Instance.IsAuthenticationComplete);
            yield return _cloudSaveFlow.PrepareSaveDataRoutine(() => SceneManager.LoadScene(_gameSceneName));
        }
        if (this != null && isActiveAndEnabled)
        {
            _isStarting = false;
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
    /// 인증 결과에 맞춰 상태 문구와 수동 로그인 버튼을 갱신한다.
    /// </summary>
    private void HandleAuthenticationChanged(bool isAuthenticated)
    {
        GooglePlayManager manager = GooglePlayManager.Instance;
        UpdateAuthenticationUI(isAuthenticated, manager != null && manager.IsAuthenticationComplete);
    }

    /// <summary>
    /// 저장 확인과 업로드 상태를 로비의 상태 문구에 전달한다.
    /// </summary>
    private void HandleCloudSaveStatusChanged(string message)
    {
        _lobbyView.SetCloudSaveStatus(message);
        GooglePlayManager manager = GooglePlayManager.Instance;
        _lobbyView.SetSignedInPresentation(manager.IsAuthenticated, manager.GetAuthenticatedDisplayName(),
            SaveManager.Instance.CloudSaveService.IsCloudSaveEnabled);
    }

    /// <summary>
    /// 인증 상태를 표시하고 미인증 상태에서는 수동 로그인 버튼을 유지한다.
    /// </summary>
    private void UpdateAuthenticationUI(bool isAuthenticated, bool isAuthenticationComplete)
    {
        _lobbyView.SetSignedInPresentation(isAuthenticated, GooglePlayManager.Instance.GetAuthenticatedDisplayName(),
            SaveManager.Instance.CloudSaveService.IsCloudSaveEnabled);
        _lobbyView.SetAuthenticationStatus(isAuthenticated
            ? "Google Play Games 로그인됨"
            : isAuthenticationComplete
                ? "Google Play Games 로그인 안 됨"
                : "Google Play Games 로그인 확인 중…");
        _lobbyView.SetManualLoginAvailable(!isAuthenticated);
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

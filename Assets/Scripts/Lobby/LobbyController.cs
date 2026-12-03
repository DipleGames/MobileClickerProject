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
        _lobbyView.LeaderboardRequested += HandleLeaderboardRequested;
        _lobbyView.PrivacyPolicyRequested += HandlePrivacyPolicyRequested;
    }

    /// <summary>
    /// 로비 화면 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        _cloudSaveFlow?.Cancel();
        if (_lobbyView == null)
        {
            return;
        }

        _lobbyView.StartGameRequested -= HandleStartGameRequested;
        _lobbyView.LeaderboardRequested -= HandleLeaderboardRequested;
        _lobbyView.PrivacyPolicyRequested -= HandlePrivacyPolicyRequested;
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
        StartCoroutine(StartAfterSavePreparation());
    }

    /// <summary>
    /// 클라우드 저장 선택이 끝날 때까지 기다리고 게임 씬을 연다.
    /// </summary>
    private IEnumerator StartAfterSavePreparation()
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
            _cloudSaveFlow = new LobbyCloudSaveFlow(_lobbyView, manager.LocalSaveService, manager.CloudSaveService);
            yield return _cloudSaveFlow.Prepare(() => SceneManager.LoadScene(_gameSceneName));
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
}

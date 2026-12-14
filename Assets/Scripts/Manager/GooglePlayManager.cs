using System;
using System.Collections;
using UnityEngine;
#if GOOGLE_PLAY_GAMES
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

/// <summary>
/// Google Play Games 자동 인증을 관리하고 온라인 기능에 접근점을 제공한다.
/// </summary>
public class GooglePlayManager : SingleTon<GooglePlayManager>
{
    private const string _stageLeaderboardId = "CgkI-ZyA-50FEAIQAQ"; // Play Console에서 생성한 최고 스테이지 리더보드 ID
    private const float _authenticationDebugDisplayDuration = 3f; // 인증 성공 디버그 표시 시간(초)
    private LeaderboardService _leaderboardService; // 최고 스테이지 랭킹 서비스
    private int _highestStageToSubmit; // 인증 후 제출할 최고 스테이지
    private string _authenticationDebugMessage; // 화면에 잠시 표시할 인증 성공 메시지
    private float _authenticationDebugExpiresAt; // 인증 성공 메시지가 사라질 시각
    private GUIStyle _authenticationDebugStyle; // 인증 성공 디버그 메시지 스타일

    public bool IsAuthenticated { get; private set; }
    public bool IsAuthenticationComplete { get; private set; }
    public event Action<bool> OnAuthenticationChanged;
    public event Action<string, bool> OnManualAuthenticationCompleted;

    /// <summary>
    /// SDK에서 현재 인증된 계정의 식별자를 읽어 저장 계정 변경을 확인한다.
    /// </summary>
    public string GetAuthenticatedPlayerId()
    {
#if GOOGLE_PLAY_GAMES
        if (Application.platform == RuntimePlatform.Android && PlayGamesPlatform.Instance.IsAuthenticated())
        {
            return PlayGamesPlatform.Instance.GetUserId();
        }
#endif
        return null;
    }

    /// <summary>
    /// 인증된 Google Play Games 프로필의 실제 표시 이름을 반환한다.
    /// </summary>
    public string GetAuthenticatedDisplayName()
    {
#if GOOGLE_PLAY_GAMES
        if (Application.platform == RuntimePlatform.Android && PlayGamesPlatform.Instance.IsAuthenticated())
        {
            return PlayGamesPlatform.Instance.GetUserDisplayName();
        }
#endif
        return null;
    }

    /// <summary>
    /// 씬 로드 전에 GPGS 매니저 오브젝트를 준비한다.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateManager()
    {
        if (Instance != null)
        {
            return;
        }

        GameObject managerObject = new GameObject(nameof(GooglePlayManager));
        managerObject.AddComponent<GooglePlayManager>();
    }

    /// <summary>
    /// 중복 매니저를 제거하고 리더보드 서비스를 초기화한다.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
        {
            return;
        }

        DontDestroyOnLoad(gameObject);
#if GOOGLE_PLAY_GAMES
        PlayGamesPlatform.DebugLogEnabled = true;
        Debug.Log("Google Play Games SDK 상세 디버그 로그를 활성화했습니다.");
#endif
        _leaderboardService = new LeaderboardService(_stageLeaderboardId, () => IsAuthenticated);
    }

    /// <summary>
    /// 자동 인증을 시작하고 게임 초기화 후 최고 스테이지 변경을 구독한다.
    /// </summary>
    private IEnumerator Start()
    {
        AuthenticateAutomatically();

        while (GameManager.Instance == null || !GameManager.Instance.IsGameInitialized)
        {
            yield return null;
        }

        StageManager.Instance.OnChangedStage += HandleStageChanged;
        HandleStageChanged(StageManager.Instance.CurrentStage);
    }

    /// <summary>
    /// Play Games Services v2 자동 인증을 시작한다.
    /// </summary>
    private void AuthenticateAutomatically()
    {
#if GOOGLE_PLAY_GAMES
        if (Application.platform == RuntimePlatform.Android)
        {
            PlayGamesPlatform.Instance.Authenticate(HandleAuthenticationResult);
            return;
        }
#endif

        IsAuthenticated = false;
        IsAuthenticationComplete = true;
        Debug.Log("Google Play Games 인증은 Android 기기와 플러그인 설정이 완료된 경우에만 시작됩니다.");
    }

    /// <summary>
    /// 자동 인증에 실패한 경우 사용자가 요청한 수동 인증을 시작한다.
    /// </summary>
    public void RequestManualAuthentication()
    {
#if GOOGLE_PLAY_GAMES
        if (Application.platform != RuntimePlatform.Android)
        {
            CompleteManualAuthentication("Android 기기에서만 Google Play Games 로그인을 사용할 수 있습니다.", false);
            return;
        }

        PlayGamesPlatform.Instance.ManuallyAuthenticate(status =>
        {
            bool isAuthenticated = status == SignInStatus.Success;
            IsAuthenticated = isAuthenticated;
            IsAuthenticationComplete = true;
            OnAuthenticationChanged?.Invoke(isAuthenticated);
            string result = $"수동 로그인 결과: {status}";
            Debug.Log($"Google Play Games {result}");
            if (isAuthenticated && _highestStageToSubmit > 0)
            {
                _leaderboardService.SubmitScore(_highestStageToSubmit);
            }
            if (isAuthenticated)
            {
                ShowAuthenticationDebugMessage("Google Play Games 로그인 성공");
            }
            OnManualAuthenticationCompleted?.Invoke(result, isAuthenticated);
        });
#else
        CompleteManualAuthentication("Google Play Games 플러그인 컴파일 설정이 없습니다.", false);
#endif
    }

    /// <summary>
    /// 수동 로그인 실패 정보를 Logcat과 연결된 화면에 전달한다.
    /// </summary>
    private void CompleteManualAuthentication(string result, bool isAuthenticated)
    {
        Debug.LogWarning($"Google Play Games 수동 {result}");
        OnManualAuthenticationCompleted?.Invoke(result, isAuthenticated);
    }

#if GOOGLE_PLAY_GAMES
    /// <summary>
    /// 인증 결과를 저장하고 성공 메시지를 표시하며 대기 중인 최고 스테이지 점수를 제출한다.
    /// </summary>
    private void HandleAuthenticationResult(SignInStatus status)
    {
        IsAuthenticated = status == SignInStatus.Success;
        IsAuthenticationComplete = true;
        OnAuthenticationChanged?.Invoke(IsAuthenticated);

        if (IsAuthenticated && _highestStageToSubmit > 0)
        {
            _leaderboardService.SubmitScore(_highestStageToSubmit);
        }

        if (!IsAuthenticated)
        {
            Debug.LogWarning($"Google Play Games 자동 인증에 실패했습니다: {status}. 로컬 게임 진행은 계속합니다.");
        }
        else
        {
            Debug.Log("Google Play Games 자동 인증에 성공했습니다.");
            ShowAuthenticationDebugMessage("Google Play Games 인증 성공");
        }
    }
#endif

    /// <summary>
    /// 인증 성공 디버그 메시지를 화면 상단에 잠시 표시한다.
    /// </summary>
    private void ShowAuthenticationDebugMessage(string message)
    {
        _authenticationDebugMessage = message;
        _authenticationDebugExpiresAt = Time.unscaledTime + _authenticationDebugDisplayDuration;
    }

    /// <summary>
    /// 인증 성공 메시지가 표시 시간 안에 있을 때 화면에 그린다.
    /// </summary>
    private void OnGUI()
    {
        if (string.IsNullOrEmpty(_authenticationDebugMessage) || Time.unscaledTime >= _authenticationDebugExpiresAt)
        {
            return;
        }

        Rect safeArea = Screen.safeArea;
        float width = Mathf.Max(0f, Mathf.Min(safeArea.width - 48f, 760f));
        float height = 88f;
        float topInset = Screen.height - safeArea.yMax;
        Rect messageRect = new Rect(safeArea.x + (safeArea.width - width) * 0.5f, topInset + safeArea.height * 0.08f, width, height);
        _authenticationDebugStyle ??= new GUIStyle(GUI.skin.box);
        _authenticationDebugStyle.alignment = TextAnchor.MiddleCenter;
        _authenticationDebugStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(width / 20f), 16, 36);
        _authenticationDebugStyle.normal.textColor = Color.white;
        GUI.Box(messageRect, _authenticationDebugMessage, _authenticationDebugStyle);
    }

    /// <summary>
    /// 새 스테이지 도달 정보를 기록하고 인증된 경우 최고 점수를 제출한다.
    /// </summary>
    private void HandleStageChanged(int stage)
    {
        _highestStageToSubmit = Math.Max(_highestStageToSubmit, stage);
        if (IsAuthenticated)
        {
            _leaderboardService.SubmitScore(_highestStageToSubmit);
        }
    }

    /// <summary>
    /// 최고 스테이지 리더보드의 기본 화면을 연다.
    /// </summary>
    public void ShowHighestStageLeaderboard()
    {
        _leaderboardService.ShowLeaderboard();
    }

    /// <summary>
    /// 스테이지 변경 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this && StageManager.Instance != null)
        {
            StageManager.Instance.OnChangedStage -= HandleStageChanged;
        }
    }

}

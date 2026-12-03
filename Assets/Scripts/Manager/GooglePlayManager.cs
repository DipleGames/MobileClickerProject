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
public class GooglePlayManager : MonoBehaviour
{
    private const string _stageLeaderboardId = "CgkI-ZyA-50FEAIQAQ"; // Play Console에서 생성한 최고 스테이지 리더보드 ID
    private static GooglePlayManager _instance; // 런타임 GPGS 매니저 인스턴스
    private LeaderboardService _leaderboardService; // 최고 스테이지 랭킹 서비스
    private int _highestStageToSubmit; // 인증 후 제출할 최고 스테이지

    public static GooglePlayManager Instance => _instance;
    public bool IsAuthenticated { get; private set; }
    public event Action<bool> OnAuthenticationChanged;

    /// <summary>
    /// 씬 로드 전에 GPGS 매니저 오브젝트를 준비한다.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateManager()
    {
        if (_instance != null)
        {
            return;
        }

        GooglePlayManager existingManager = FindFirstObjectByType<GooglePlayManager>();
        if (existingManager != null)
        {
            _instance = existingManager;
            return;
        }

        GameObject managerObject = new GameObject(nameof(GooglePlayManager));
        _instance = managerObject.AddComponent<GooglePlayManager>();
        DontDestroyOnLoad(managerObject);
    }

    /// <summary>
    /// 중복 매니저를 제거하고 리더보드 서비스를 초기화한다.
    /// </summary>
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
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
        Debug.Log("Google Play Games 인증은 Android 기기와 플러그인 설정이 완료된 경우에만 시작됩니다.");
    }

#if GOOGLE_PLAY_GAMES
    /// <summary>
    /// 인증 결과를 저장하고 대기 중인 최고 스테이지 점수를 제출한다.
    /// </summary>
    private void HandleAuthenticationResult(SignInStatus status)
    {
        IsAuthenticated = status == SignInStatus.Success;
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
        }
    }
#endif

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
    /// 스테이지 변경 이벤트 구독을 해제하고 인스턴스를 정리한다.
    /// </summary>
    private void OnDestroy()
    {
        if (StageManager.Instance != null)
        {
            StageManager.Instance.OnChangedStage -= HandleStageChanged;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }
}

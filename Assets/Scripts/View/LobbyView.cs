using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 로비 버튼 입력과 안내 메시지 표시를 담당한다.
/// </summary>
public sealed class LobbyView : MonoBehaviour
{
    [SerializeField] private Button _adPrivacyOptionsButton; // UMP 개인정보 설정을 여는 별도 버튼이다.
    public event Action AdPrivacyOptionsRequested; // 광고 개인정보 설정 요청이다.
    [SerializeField] private Button _startButton; // 게임 시작 버튼
    [SerializeField] private Button _leaderboardButton; // 순위표 버튼
    [SerializeField] private Button _privacyButton; // 개인정보 처리방침 버튼
    [SerializeField] private TextMeshProUGUI _feedbackText; // 인증 상태 안내 문구
    [SerializeField] private TextMeshProUGUI _authenticationStatusText; // 하이라키에 배치한 상시 인증 상태 문구
    [SerializeField] private Button _manualLoginButton; // 하이라키에 배치한 Google Play Games 수동 로그인 버튼
    [SerializeField] private CloudSaveChoiceView _saveChoiceView; // 씬에 배치한 클라우드 및 백업 선택 창
    [SerializeField] private TextMeshProUGUI _cloudStatusText; // 현재 클라우드 저장 처리 상태
    private bool _isManualLoginBusy; // 수동 로그인이 진행 중인지 여부
    [SerializeField] private GameObject _signedInPanel; // 로그인 성공 상태를 표시하는 녹색 패널이다.
    [SerializeField] private TMP_Text _profileNameText; // 인증 계정의 실제 표시 이름이다.
    [SerializeField] private TMP_Text _signedInCloudText; // 로그인 패널의 실제 클라우드 상태다.
    private bool _isSignedIn; // 로그인 성공 패널 표시 여부다.

    public event Action StartGameRequested;
    public event Action LeaderboardRequested;
    public event Action PrivacyPolicyRequested;
    public event Action ManualAuthenticationRequested;

    /// <summary>
    /// 버튼 입력을 로비 이벤트에 연결한다.
    /// </summary>
    private void Awake()
    {
        if (_adPrivacyOptionsButton != null)
        {
            _adPrivacyOptionsButton.onClick.AddListener(RequestAdPrivacyOptions);
            _adPrivacyOptionsButton.gameObject.SetActive(false);
        }
        _startButton.onClick.AddListener(RequestStartGame);
        _leaderboardButton.onClick.AddListener(RequestLeaderboard);
        _privacyButton.onClick.AddListener(RequestPrivacyPolicy);
        _manualLoginButton.onClick.AddListener(RequestManualAuthentication);
        _feedbackText.gameObject.SetActive(false);
    }

    /// <summary>광고 개인정보 설정 요청을 컨트롤러에 전달한다.</summary>
    private void RequestAdPrivacyOptions()
    {
        AdPrivacyOptionsRequested?.Invoke();
    }

    /// <summary>UMP가 요구할 때만 개인정보 설정 버튼을 표시하고 폼 처리 중에는 잠근다.</summary>
    public void SetAdPrivacyOptionsAvailable(bool required, bool interactable)
    {
        if (_adPrivacyOptionsButton != null)
        {
            _adPrivacyOptionsButton.gameObject.SetActive(required);
            _adPrivacyOptionsButton.interactable = interactable;
        }
    }

    /// <summary>
    /// 게임 시작 요청을 전달한다.
    /// </summary>
    private void RequestStartGame()
    {
        StartGameRequested?.Invoke();
    }

    /// <summary>
    /// 순위표 표시 요청을 전달한다.
    /// </summary>
    private void RequestLeaderboard()
    {
        LeaderboardRequested?.Invoke();
    }

    /// <summary>
    /// 개인정보 처리방침 표시 요청을 전달한다.
    /// </summary>
    private void RequestPrivacyPolicy()
    {
        PrivacyPolicyRequested?.Invoke();
    }

    /// <summary>
    /// 수동 로그인 요청을 컨트롤러에 전달한다.
    /// </summary>
    private void RequestManualAuthentication()
    {
        ManualAuthenticationRequested?.Invoke();
    }

    /// <summary>
    /// Google Play Games 인증 상태를 로비에 계속 표시한다.
    /// </summary>
    public void SetAuthenticationStatus(string message)
    {
        _authenticationStatusText.text = message;
    }

    /// <summary>
    /// 클라우드 저장 처리 상태를 배치된 문구에 표시한다.
    /// </summary>
    public void SetCloudSaveStatus(string message)
    {
        _cloudStatusText.text = message;
        if (_signedInCloudText != null)
        {
            _signedInCloudText.text = message;
        }
    }

    /// <summary>
    /// 인증 결과에 따라 성공 패널과 실제 계정명 및 클라우드 상태를 표시한다.
    /// </summary>
    public void SetSignedInPresentation(bool signedIn, string displayName, bool cloudEnabled)
    {
        _isSignedIn = signedIn;
        if (_signedInPanel == null)
        {
            return;
        }
        _signedInPanel.SetActive(signedIn);
        _authenticationStatusText.gameObject.SetActive(!signedIn);
        _cloudStatusText.gameObject.SetActive(!signedIn);
        _manualLoginButton.gameObject.SetActive(!signedIn);
        _profileNameText.text = string.IsNullOrWhiteSpace(displayName) ? "Google Play Games 계정" : displayName;
        _signedInCloudText.text = cloudEnabled ? "클라우드 저장 ON" : _cloudStatusText.text;
        _signedInCloudText.color = cloudEnabled ? new Color(0.45f, 1f, 0.32f) : new Color(0.8f, 0.87f, 0.8f);
    }

    /// <summary>
    /// 인증되지 않은 동안 수동 로그인 버튼을 표시한다.
    /// </summary>
    public void SetManualLoginAvailable(bool available)
    {
        _manualLoginButton.gameObject.SetActive(available && !_isSignedIn);
        _manualLoginButton.interactable = available && !_isManualLoginBusy;
    }

    /// <summary>
    /// 수동 로그인 요청 중 버튼을 잠그고 결과에 따라 다시 표시한다.
    /// </summary>
    public void SetManualLoginBusy(bool busy)
    {
        _isManualLoginBusy = busy;
        _manualLoginButton.interactable = !_isManualLoginBusy;
    }

    /// <summary>
    /// 안내 메시지를 잠시 표시한다.
    /// </summary>
    public void ShowFeedbackMessage(string message)
    {
        CancelInvoke(nameof(HideFeedbackMessage));
        _feedbackText.text = message;
        _feedbackText.gameObject.SetActive(true);
        Invoke(nameof(HideFeedbackMessage), 2.5f);
    }

    /// <summary>
    /// 안내 메시지를 숨긴다.
    /// </summary>
    private void HideFeedbackMessage()
    {
        _feedbackText.gameObject.SetActive(false);
    }

    /// <summary>
    /// 저장 확인 중 로비 버튼의 중복 요청을 막는다.
    /// </summary>
    public void SetBusy(bool busy)
    {
        _startButton.interactable = !busy;
        _leaderboardButton.interactable = !busy;
        _privacyButton.interactable = !busy;
        if (_manualLoginButton != null)
        {
            _manualLoginButton.interactable = !busy && !_isManualLoginBusy;
        }
    }

    /// <summary>
    /// 씬에 배치된 창으로 클라우드 확인과 백업 복원을 선택받는다.
    /// </summary>
    public void ShowSaveChoice(string message, string firstLabel, string secondLabel, Action<bool> completed)
    {
        _saveChoiceView.Show(message, firstLabel, secondLabel, completed);
    }

    /// <summary>
    /// 진행 중인 저장 확인 선택 창을 닫는다.
    /// </summary>
    public void HideSaveChoice()
    {
        _saveChoiceView.Hide();
    }
}

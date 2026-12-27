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
    [SerializeField] private GameObject _feedbackPanel; // 일시 안내 문구와 배경을 함께 표시하는 패널
    [SerializeField] private TextMeshProUGUI _feedbackText; // 인증과 저장 처리 안내 문구
    [SerializeField] private TextMeshProUGUI _authenticationStatusText; // 하이라키에 배치한 상시 인증 상태 문구
    [SerializeField] private Button _manualLoginButton; // 하이라키에 배치한 Google Play Games 수동 로그인 버튼
    [SerializeField] private CloudSaveChoiceView _saveChoiceView; // 씬에 배치한 클라우드 및 백업 선택 창
    [SerializeField] private TextMeshProUGUI _cloudStatusText; // 현재 클라우드 저장 처리 상태
    [SerializeField] private TMP_Text _profileNameText; // 상단 프로필의 계정명 또는 게스트 표시
    [SerializeField] private TMP_Text _goldText; // 상단 골드 보유량이다.
    [SerializeField] private TMP_Text _diamondText; // 다이아 상점의 진입 위치와 서버에서 받은 잔액이다.
    [SerializeField] private TMP_Text _stageText; // 전투 시작 버튼 위의 복귀 스테이지다.
    [SerializeField] private TMP_Text _stageShadow; // 도트 글자 아래의 그림자다.
    [SerializeField] private TMP_Text _loginLabel; // 수동 로그인 진행과 재시도를 안내한다.
    [SerializeField] private GameObject _cloudIcon; // 확인된 클라우드 상태 옆의 아이콘이다.
    [SerializeField] private ProfilePopup _profilePopup; // 상단 프로필을 누르면 열리는 플레이어 정보 창이다.
    [SerializeField] private InventoryPopup _inventoryPopup; // 로비 가방 버튼으로 여는 보유 아이템 목록이다.
    private bool _isManualLoginBusy; // 수동 로그인이 진행 중인지 여부
    private bool _isStarting; // 전투 시작을 위한 저장 선택 진행 여부

    public event Action StartGameRequested;
    public event Action PrivacyPolicyRequested;
    public event Action ManualAuthenticationRequested;

    /// <summary>
    /// 로비 전용 버튼 입력을 연결하고 안내 영역을 초기화한다.
    /// </summary>
    private void Awake()
    {
        if (_adPrivacyOptionsButton != null)
        {
            _adPrivacyOptionsButton.onClick.AddListener(RequestAdPrivacyOptions);
            _adPrivacyOptionsButton.gameObject.SetActive(false);
        }
        _startButton.onClick.AddListener(RequestStartGame);
        _privacyButton.onClick.AddListener(RequestPrivacyPolicy);
        _manualLoginButton.onClick.AddListener(RequestManualAuthentication);
        HideFeedbackMessage();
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
    /// 정상 저장 중에는 구름 체크와 연결 표시를 유지하고, 연결 대기와 저장 충돌은 구분해 안내한다.
    /// </summary>
    public void SetCloudSaveStatus(string message)
    {
        bool connected = message is "클라우드 저장 확인 완료" or "클라우드 저장 요청 중"
            or "SDK 저장 접수 완료 · 서버 반영은 별도 동기화";
        _cloudIcon.SetActive(connected);
        _cloudStatusText.text = message switch
        {
            _ when connected => "<color=#A5E6DA>클라우드 연결됨</color>",
            "클라우드 저장 확인 전" or "클라우드 저장 확인 중" => "클라우드 연결 중…",
            "기기 저장 완료 · 업로드 대기 중" or "클라우드 재연결 대기 중" => "동기화 대기 중",
            _ => message
        };
    }

    /// <summary>인증된 계정 이름 또는 게스트 표시를 상단에 연결한다.</summary>
    public void SetProfileName(string displayName)
    {
        _profileNameText.text = displayName;
    }

    /// <summary>기존 상단 다이아 위치에 열기 버튼을 붙이고 로비 안전 영역에 상점 팝업을 둔다.</summary>
    internal DiamondShopView CreateDiamondShop()
    {
        GameObject asset = Resources.Load<GameObject>("DiamondShop");
        if (asset == null || !asset.TryGetComponent(out DiamondShopView prefab) ||
            string.IsNullOrEmpty(prefab.ServerAddress))
        {
            return null;
        }
        DiamondShopView shop = Instantiate(prefab, _diamondText.transform.parent.parent);
        shop.Bind(_diamondText);
        return shop;
    }

    /// <summary>로비 저장본으로 골드, 복귀 스테이지, 상세 정보와 가방을 갱신하고 상점 잔액은 계정 선택 중에만 비운다.</summary>
    internal void SetProfileProgress(SaveData data, LobbyProgress progress)
    {
        _goldText.text = data == null ? "-" : NumberFormatter.Format(data.Gold);
        if (data == null || string.IsNullOrEmpty(SaveManager.Instance.PlayerId) && !Application.isEditor)
        {
            _diamondText.text = "-";
        }
        string stage = data == null ? "-" : Mathf.Max(1, data.currentStage).ToString("N0");
        _stageText.text = $"<color=#FFDE96>STAGE</color>  {stage}";
        _stageShadow.text = $"STAGE  {stage}";
        _profilePopup.SetProfile(_profileNameText.text, data, progress);
        _inventoryPopup.SetItems(data?.itemDatas);
    }

    /// <summary>
    /// 인증되지 않은 동안 수동 로그인 버튼을 표시한다.
    /// </summary>
    public void SetManualLoginAvailable(bool available)
    {
        _manualLoginButton.gameObject.SetActive(available);
    }

    /// <summary>
    /// 수동 로그인 요청 중 버튼을 잠그고 결과에 따라 다시 표시한다.
    /// </summary>
    public void SetManualLoginBusy(bool busy)
    {
        _isManualLoginBusy = busy;
        _loginLabel.text = busy ? "로그인 중" : "로그인";
        _startButton.interactable = !busy && !_isStarting;
        _manualLoginButton.interactable = !_isManualLoginBusy && !_isStarting;
    }

    /// <summary>수동 인증에 실패하면 게스트 진행 유지와 재시도 방법을 표시한다.</summary>
    public void ShowManualLoginRetry()
    {
        _loginLabel.text = "다시 로그인";
        SetCloudSaveStatus("로그인 실패 · 게스트 유지");
    }

    /// <summary>
    /// 안내 메시지를 잠시 표시한다.
    /// </summary>
    public void ShowFeedbackMessage(string message)
    {
        CancelInvoke(nameof(HideFeedbackMessage));
        _feedbackText.text = message;
        _feedbackPanel.SetActive(true);
        Invoke(nameof(HideFeedbackMessage), 2.5f);
    }

    /// <summary>
    /// 안내 메시지를 숨긴다.
    /// </summary>
    internal void HideFeedbackMessage()
    {
        _feedbackPanel.SetActive(false);
    }

    /// <summary>
    /// 저장 확인 중 로비 버튼의 중복 요청을 막는다.
    /// </summary>
    public void SetBusy(bool busy)
    {
        _isStarting = busy;
        _startButton.interactable = !busy && !_isManualLoginBusy;
        _leaderboardButton.interactable = !busy;
        _privacyButton.interactable = !busy;
        _manualLoginButton.interactable = !busy && !_isManualLoginBusy;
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

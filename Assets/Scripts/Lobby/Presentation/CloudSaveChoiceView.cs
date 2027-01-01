using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 씬에 미리 배치한 저장 확인 창의 문구와 선택 입력을 담당한다.
/// </summary>
public sealed class CloudSaveChoiceView : MonoBehaviour
{
    [Serializable]
    private sealed class SaveCard
    {
        [SerializeField] private TMP_Text _time; // 기기 시간으로 변환한 저장 시각이다.
        [SerializeField] private TMP_Text _stage; // 이어서 플레이할 스테이지다.
        [SerializeField] private TMP_Text _refinement; // 저장 당시 무기 재련 단계다.
        [SerializeField] private TMP_Text _gold; // 저장 당시 골드 잔액이다.

        /// <summary>환생 후 낮아진 층을 구분할 수 있도록 비교와 최종 확인에 환생 횟수를 함께 표시한다.</summary>
        public void Show(SaveData data)
        {
            _time.text = DateTimeOffset.TryParse(data.lastSaveTime, out DateTimeOffset savedAt)
                ? savedAt.ToLocalTime().ToString("M월 d일  HH:mm 저장")
                : "저장 시간 확인 불가";
            int stage = Math.Max(1, data.currentStage);
            _stage.text = data.rebirth.count == 0 ? $"스테이지 {stage}" : $"환생 {data.rebirth.count}회 · {stage}층";
            _refinement.text = $"무기 재련 +{data.refinementLevel}";
            string gold = data.currentScoreExponent == 0 && data.currentScore < 1_000_000_000
                ? data.currentScore.ToString("N0")
                : NumberFormatter.Format(data.Gold);
            _gold.text = $"{gold} 골드";
        }
    }

    [SerializeField] private GameObject _panel; // 하이라키에서 편집하는 저장 확인 창
    [SerializeField] private GameObject _prompt; // 게스트 입장이나 기존 백업 연결 등에 쓰는 일반 안내다.
    [SerializeField] private TextMeshProUGUI _messageText; // 저장 비교와 복원 안내 문구
    [SerializeField] private Button _firstButton; // 클라우드 우선 선택 또는 재시도 버튼
    [SerializeField] private Button _secondButton; // 백업 복원 또는 취소 버튼
    [SerializeField] private TMP_Text _firstButtonText; // 첫 번째 선택지 문구
    [SerializeField] private TMP_Text _secondButtonText; // 두 번째 선택지 문구
    [SerializeField] private GameObject _comparison; // 두 기록을 동시에 보여 주는 화면이다.
    [SerializeField] private SaveCard _deviceCard; // 이 기기에 남은 기록이다.
    [SerializeField] private SaveCard _cloudCard; // Google Play에서 읽은 기록이다.
    [SerializeField] private Button _deviceButton; // 기기 기록을 선택해 확인 화면을 연다.
    [SerializeField] private Button _cloudButton; // Google Play 기록을 선택해 확인 화면을 연다.
    [SerializeField] private GameObject _confirmation; // 교체할 기록을 안내하고 선택을 확정하는 화면이다.
    [SerializeField] private SaveCard _selectedCard; // 이어서 플레이할 기록이다.
    [SerializeField] private GameObject _deviceHeader; // 확인 화면의 기기 아이콘과 제목이다.
    [SerializeField] private GameObject _cloudHeader; // 확인 화면의 Google Play 아이콘과 제목이다.
    [SerializeField] private TMP_Text _replacement; // 어떤 기록을 어떤 기록으로 바꿀지 표시한다.
    [SerializeField] private Button _backButton; // 두 기록을 다시 비교한다.
    [SerializeField] private Button _continueButton; // 선택을 확정하고 저장 처리를 진행한다.
    private SaveData _local; // 비교 중인 기기 저장본이다.
    private SaveData _cloud; // 비교 중인 Google Play 저장본이다.
    private bool _useCloud; // 현재 확인 화면에서 선택한 기록이 Google Play인지 나타낸다.
    private Action<bool> _completed; // 현재 선택을 전달할 콜백

    /// <summary>
    /// 일반 안내와 기록 비교, 재선택, 최종 확인 버튼을 연결하고 창을 숨긴다.
    /// </summary>
    private void Awake()
    {
        _firstButton.onClick.AddListener(HandleFirstOptionClicked);
        _secondButton.onClick.AddListener(HandleSecondOptionClicked);
        _deviceButton.onClick.AddListener(() => ShowConfirmation(false));
        _cloudButton.onClick.AddListener(() => ShowConfirmation(true));
        _backButton.onClick.AddListener(ShowRecords);
        _continueButton.onClick.AddListener(() => CompleteChoice(_useCloud));
        Hide();
    }

    /// <summary>
    /// 기록 비교가 필요 없는 일반 안내와 두 선택지를 표시한다.
    /// </summary>
    public void Show(string message, string firstLabel, string secondLabel, Action<bool> completed)
    {
        _completed = completed;
        _messageText.text = message;
        _firstButtonText.text = firstLabel;
        _secondButtonText.text = secondLabel;
        _prompt.SetActive(true);
        _comparison.SetActive(false);
        _confirmation.SetActive(false);
        _panel.SetActive(true);
    }

    /// <summary>아직 진행을 교체하지 않고 같은 계정의 두 저장본을 나란히 표시한다.</summary>
    public void ShowComparison(SaveData local, SaveData cloud, Action<bool> completed)
    {
        _local = local;
        _cloud = cloud;
        _completed = completed;
        _deviceCard.Show(local);
        _cloudCard.Show(cloud);
        _prompt.SetActive(false);
        ShowRecords();
        _panel.SetActive(true);
    }

    /// <summary>최초 선택과 다시 선택 모두 처음 불러온 두 기록을 그대로 보여 준다.</summary>
    private void ShowRecords()
    {
        _confirmation.SetActive(false);
        _comparison.SetActive(true);
    }

    /// <summary>선택된 기록과 교체 방향을 표시하고 이어하기를 누를 때까지 결정을 보류한다.</summary>
    private void ShowConfirmation(bool useCloud)
    {
        _useCloud = useCloud;
        _selectedCard.Show(useCloud ? _cloud : _local);
        _deviceHeader.SetActive(!useCloud);
        _cloudHeader.SetActive(useCloud);
        int deviceStage = Math.Max(1, _local.currentStage);
        int cloudStage = Math.Max(1, _cloud.currentStage);
        _replacement.text = useCloud
            ? $"<color=#FFBD99>이 기기의 스테이지 {deviceStage} 기록이</color>\nGoogle Play의 스테이지 {cloudStage} 기록으로 바뀌어요."
            : $"<color=#FFBD99>Google Play의 스테이지 {cloudStage} 기록이</color>\n이 기기의 스테이지 {deviceStage} 기록으로 바뀌어요.";
        _comparison.SetActive(false);
        _confirmation.SetActive(true);
    }

    /// <summary>
    /// 보류 중인 선택과 두 저장본의 참조를 해제하고 창을 숨긴다.
    /// </summary>
    public void Hide()
    {
        _completed = null;
        _local = null;
        _cloud = null;
        _panel.SetActive(false);
    }

    /// <summary>
    /// 첫 번째 선택을 전달한다.
    /// </summary>
    private void HandleFirstOptionClicked()
    {
        CompleteChoice(true);
    }

    /// <summary>
    /// 두 번째 선택을 전달한다.
    /// </summary>
    private void HandleSecondOptionClicked()
    {
        CompleteChoice(false);
    }

    /// <summary>
    /// 중복 입력을 막도록 창을 숨긴 뒤 선택 결과를 전달한다.
    /// </summary>
    private void CompleteChoice(bool first)
    {
        Action<bool> completed = _completed;
        Hide();
        completed?.Invoke(first);
    }

    /// <summary>
    /// 로비 이탈 시 남은 선택을 취소한다.
    /// </summary>
    private void OnDisable()
    {
        Hide();
    }
}

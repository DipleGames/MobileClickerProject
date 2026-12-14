using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RefinementView : MonoBehaviour
{
    [SerializeField] private Button _refinementButton; // 패널 내부의 재련 시도 버튼이다.
    [SerializeField] private TextMeshProUGUI _buttonText; // 재련 가능 상태를 표시하는 버튼 문구다.
    [SerializeField] private Image _weaponIcon; // 현재 단계의 무기 이미지다.
    [SerializeField] private TextMeshProUGUI _levelText; // 현재 단계와 다음 단계 표시다.
    [SerializeField] private TextMeshProUGUI _successRateText; // 성공 확률 표시다.
    [SerializeField] private TextMeshProUGUI _maintainRateText; // 단계 유지 확률 표시다.
    [SerializeField] private TextMeshProUGUI _failureRateText; // 실패 확률 표시다.
    [SerializeField] private TextMeshProUGUI _attackMultiplierText; // 공격력 배율 표시다.

    private RefinementManager _manager; // 재련 단계 변경을 구독한 매니저다.
    private ScoreManager _scoreManager; // 보유 골드 변경을 구독한 매니저다.
    private double _cost; // 현재 버튼에 표시할 재련 비용이다.
    private bool _canAttempt; // 확률 설정과 단계 상한을 기준으로 재련 가능한 상태다.

    /// <summary>재련 입력과 단계·골드 변경을 구독하고 현재 정보를 표시한다.</summary>
    private void OnEnable()
    {
        _manager = RefinementManager.Instance;
        _scoreManager = ScoreManager.Instance;
        _manager.OnRefinementChanged += UpdateRefinementUI;
        _scoreManager.OnGoldChanged += HandleGoldChanged;
        _refinementButton.onClick.AddListener(HandleRefinementButtonClicked);
        UpdateRefinementUI();
    }

    /// <summary>뷰가 비활성화될 때 기존 매니저와 재련 버튼의 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_manager != null)
        {
            _manager.OnRefinementChanged -= UpdateRefinementUI;
        }
        if (_scoreManager != null)
        {
            _scoreManager.OnGoldChanged -= HandleGoldChanged;
        }
        _refinementButton.onClick.RemoveListener(HandleRefinementButtonClicked);
    }

    /// <summary>재련을 요청하고 시도가 거절되면 현재 조건을 다시 표시한다.</summary>
    private void HandleRefinementButtonClicked()
    {
        if (!_manager.TryRefine())
        {
            UpdateRefinementUI();
        }
    }

    /// <summary>골드 변동으로 결제 가능 여부가 바뀐 경우에만 버튼을 다시 그린다.</summary>
    private void HandleGoldChanged()
    {
        if (_canAttempt && _refinementButton.interactable != (_scoreManager.CurrentScore >= _cost))
        {
            UpdateRefinementButton();
        }
    }

    /// <summary>재련 버튼에 공통 숫자 형식으로 비용을 표시하고 결제 가능 여부를 반영한다.</summary>
    private void UpdateRefinementButton()
    {
        bool canPay = _scoreManager.CurrentScore >= _cost;
        _refinementButton.interactable = canPay;
        string action = canPay ? "재련하기" : "골드 부족";
        _buttonText.text = $"{action}  {NumberFormatter.Format(_cost)}";
    }

    /// <summary>현재 무기와 확률, 재련 비용, 성공 전후 공격력 배율을 표시한다.</summary>
    public void UpdateRefinementUI()
    {
        int level = _manager.CurrentLevel;
        bool isMax = level == RefinementConfig.MaxLevel;
        bool hasRates = _manager.TryGetRefinementRates(level, out RefinementRates rates);
        _canAttempt = hasRates && !isMax;
        _weaponIcon.sprite = _manager.GetCurrentWeaponImage();
        _weaponIcon.enabled = _weaponIcon.sprite != null;

        if (!_canAttempt)
        {
            _refinementButton.interactable = false;
            _buttonText.text = hasRates ? "MAX" : "재련 불가";
            _levelText.text = hasRates ? $"+{level} MAX" : "—";
            _attackMultiplierText.text = hasRates ? $"x{_manager.RefineValue:0.00}" : "—";
            _successRateText.text = "—";
            _maintainRateText.text = "—";
            _failureRateText.text = "—";
            if (!hasRates)
            {
                Debug.LogError($"재련 +{level} 단계의 확률 설정을 확인하세요.", this);
            }
            return;
        }

        _cost = _manager.RefineCost;
        UpdateRefinementButton();
        _levelText.text = $"+{level} → +{level + 1}";
        _attackMultiplierText.text = $"<color=#FFFFFF>x{_manager.RefineValue:0.00} →</color> <color=#00FF30>x{_manager.NextRefineValue:0.00}</color>";
        _successRateText.text = $"{rates.SuccessRate:0.##}%";
        _maintainRateText.text = $"{rates.MaintainRate:0.##}%";
        _failureRateText.text = $"{rates.FailureRate:0.##}%";
    }
}

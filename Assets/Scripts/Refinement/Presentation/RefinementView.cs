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
    private AttackStat _attack; // 재련 비용에 반영되는 용사 공격력이다.
    private double _cost; // 현재 버튼에 표시할 재련 비용이다.
    private bool _canAttempt; // 확률 설정과 단계 상한을 기준으로 재련 가능한 상태다.

    /// <summary>재련 입력과 단계·골드·공격력 변경을 구독하고 현재 정보를 표시한다.</summary>
    private void OnEnable()
    {
        _manager = RefinementManager.Instance;
        _scoreManager = ScoreManager.Instance;
        _attack = StatManager.Instance.Player.Attack;
        _attack.OnStatChanged += HandleAttackChanged;
        _manager.OnRefinementChanged += UpdateRefinementUI;
        _scoreManager.OnGoldChanged += HandleGoldChanged;
        _refinementButton.onClick.AddListener(HandleRefinementButtonClicked);
        UpdateRefinementUI();
    }

    /// <summary>패널을 닫으면 재련·공격력·골드 이벤트와 버튼 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_attack != null)
        {
            _attack.OnStatChanged -= HandleAttackChanged;
        }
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

    /// <summary>공격력 변경으로 결제 금액이 달라질 때 버튼을 갱신한다.</summary>
    private void HandleAttackChanged()
    {
        if (_canAttempt && _cost != _manager.RefineCost)
        {
            UpdateRefinementButton();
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

    /// <summary>현재 탭 공격력 기준 비용과 결제 가능 여부를 버튼에 표시한다.</summary>
    private void UpdateRefinementButton()
    {
        _cost = _manager.RefineCost;
        bool canPay = _scoreManager.CurrentScore >= _cost;
        _refinementButton.interactable = canPay;
        string action = canPay ? "재련하기" : "골드 부족";
        _buttonText.text = $"{action}   |   {NumberFormatter.Format(_cost)} 골드";
        _buttonText.color = canPay ? new Color32(55, 30, 12, 255) : new Color32(255, 234, 200, 255);
    }

    /// <summary>무기와 단계, 성공 전후 배율과 확률을 표시하고 최종 단계에서는 결제를 막는다.</summary>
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
            _buttonText.color = new Color32(255, 234, 200, 255);
            _buttonText.text = hasRates ? "최고 단계 달성" : "재련 불가";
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

        UpdateRefinementButton();
        _levelText.text = $"+{level} → <color=#80E5BD>+{level + 1}</color>";
        _attackMultiplierText.text = $"x{_manager.RefineValue:0.00} → <color=#80E5BD>x{_manager.NextRefineValue:0.00}</color>";
        _successRateText.text = $"{rates.SuccessRate:0.##}%";
        _maintainRateText.text = $"{rates.MaintainRate:0.##}%";
        _failureRateText.text = $"{rates.FailureRate:0.##}%";
    }
}

using BreakInfinity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RefinementView : MonoBehaviour
{
    [SerializeField] private Button _refinementButton; // 수동 재련을 한 번 시도한다.
    [SerializeField] private TextMeshProUGUI _buttonText; // 수동 재련의 결제 가능 상태를 표시한다.
    [SerializeField] private Image _weaponIcon; // 현재 단계의 무기 이미지다.
    [SerializeField] private TextMeshProUGUI _levelText; // 현재 단계와 다음 단계 표시다.
    [SerializeField] private TextMeshProUGUI _successRateText; // 성공 확률 표시다.
    [SerializeField] private TextMeshProUGUI _maintainRateText; // 단계 유지 확률 표시다.
    [SerializeField] private TextMeshProUGUI _failureRateText; // 실패 확률 표시다.
    [SerializeField] private TextMeshProUGUI _attackMultiplierText; // 공격력 배율 표시다.
    [SerializeField] private TextMeshProUGUI _costText; // 수동과 자동에 공통인 1회 비용이다.

    [Header("재련석")]
    [SerializeField] private RefinementStoneSlot[] _stoneSlots; // 수동과 자동 재련에서 한 종류만 선택하는 재련석 칸이다.

    [Header("자동 재련")]
    [SerializeField] private Button _decreaseTargetButton; // 목표를 한 단계 낮춘다.
    [SerializeField] private Button _increaseTargetButton; // 목표를 한 단계 높인다.
    [SerializeField] private TextMeshProUGUI _targetText; // 자동으로 도달할 목표 단계다.
    [SerializeField] private Button _autoButton; // 자동 재련을 시작하거나 중지한다.
    [SerializeField] private TextMeshProUGUI _autoButtonText; // 현재 가능한 자동 재련 동작이다.
    [SerializeField] private TextMeshProUGUI _statusText; // 자동 재련 결과와 실제 결제 횟수다.

    [Header("상태별 글자색")]
    [SerializeField] private Color _disabledTextColor = new Color32(212, 196, 174, 255); // 비활성 버튼의 글자색이다.
    [SerializeField] private Color _insufficientGoldColor = new Color32(255, 150, 135, 255); // 잔액이 부족할 때의 안내색이다.

    private Color _manualTextColor; // 씬에서 지정한 수동 재련 버튼의 기본 글자색이다.
    private Color _autoTextColor; // 씬에서 지정한 자동 재련 버튼의 기본 글자색이다.
    private Color _statusTextColor; // 씬에서 지정한 진행 안내의 기본 글자색이다.
    private RefinementManager _manager; // 재련 단계 변경을 구독한 매니저다.
    private Inventory _inventory; // 전투 중 다른 경로로 재련석을 얻을 때도 수량을 갱신한다.
    private GoldManager _goldManager; // 보유 골드 변경을 구독한 매니저다.
    private StageManager _stageManager; // 최고 기록과 계층 돌파에 따른 비용 변경을 알린다.
    private AutoRefinement _auto; // 패널이 열려 있는 동안에만 진행하는 자동 재련이다.
    private BigDouble _cost; // 표시한 1회 비용이다.
    private bool _canAttempt; // 확률표와 단계 상한에 따른 시도 가능 여부다.
    private bool _canPay; // 마지막으로 표시한 결제 가능 여부다.

#if UNITY_EDITOR
    public bool IsAutoRefining => _auto != null && _auto.IsRunning;
    public System.Collections.Generic.IReadOnlyList<RefinementStoneSlot> StoneSlots => _stoneSlots;
#endif

    /// <summary>패널을 다시 열 때도 원래 색으로 돌아갈 수 있도록 첫 표시 전에 기본 글자색을 기억한다.</summary>
    private void Awake()
    {
        _manualTextColor = _buttonText.color;
        _autoTextColor = _autoButtonText.color;
        _statusTextColor = _statusText.color;
    }

    /// <summary>패널을 열면 다음 무기 교체 단계를 제안하고 각 재련석 선택과 수량, 재련 입력 및 가격 변동을 구독한다.</summary>
    private void OnEnable()
    {
        _manager = RefinementManager.Instance;
        _inventory = GameManager.Instance.Inventory;
        _goldManager = GoldManager.Instance;
        _stageManager = StageManager.Instance;
        if (_auto == null || _auto.TargetReached)
        {
            _auto = new AutoRefinement(_manager);
        }

        _manager.OnRefinementChanged += UpdateRefinementUI;
        _inventory.CountChanged += HandleItemCountChanged;
        _goldManager.OnGoldChanged += HandleGoldChanged;
        _stageManager.OnChangedStage += HandleStageChanged;
        _stageManager.OnClearedLayerCountChanged += UpdateCost;
        _refinementButton.onClick.AddListener(HandleRefinementButtonClicked);
        foreach (RefinementStoneSlot slot in _stoneSlots)
        {
            slot.Bind(HandleStoneButtonClicked);
        }
        _decreaseTargetButton.onClick.AddListener(DecreaseTarget);
        _increaseTargetButton.onClick.AddListener(IncreaseTarget);
        _autoButton.onClick.AddListener(ToggleAutoRefinement);
        UpdateRefinementUI();
        UpdateCost();
    }

    /// <summary>메뉴를 닫으면 자동 결제를 중지하고 각 재련석 선택과 인벤토리 수량, 재련 입력 및 이벤트 구독을 해제한다.</summary>
    private void OnDisable()
    {
        _auto?.Stop();
        if (_inventory != null)
        {
            _inventory.CountChanged -= HandleItemCountChanged;
        }
        if (_manager != null)
        {
            _manager.OnRefinementChanged -= UpdateRefinementUI;
        }
        if (_goldManager != null)
        {
            _goldManager.OnGoldChanged -= HandleGoldChanged;
        }
        if (_stageManager != null)
        {
            _stageManager.OnChangedStage -= HandleStageChanged;
            _stageManager.OnClearedLayerCountChanged -= UpdateCost;
        }
        _refinementButton.onClick.RemoveListener(HandleRefinementButtonClicked);
        foreach (RefinementStoneSlot slot in _stoneSlots)
        {
            slot.Unbind();
        }
        _decreaseTargetButton.onClick.RemoveListener(DecreaseTarget);
        _increaseTargetButton.onClick.RemoveListener(IncreaseTarget);
        _autoButton.onClick.RemoveListener(ToggleAutoRefinement);
    }

    /// <summary>게임이 진행되는 동안 정산이 끝난 시점에만 횟수와 버튼을 갱신한다.</summary>
    private void Update()
    {
        if (_auto.TryAdvance(Time.deltaTime))
        {
            UpdateControls();
        }
    }

    /// <summary>앱이 백그라운드로 이동하면 자동 재련을 종료하고 복귀 후에도 다시 시작하지 않는다.</summary>
    private void OnApplicationPause(bool paused)
    {
        if (paused && _auto != null && _auto.IsRunning)
        {
            _auto.Stop();
            UpdateControls();
        }
    }

    /// <summary>자동 재련이 멈춰 있을 때 다른 종류를 누르면 교체하고 같은 종류를 다시 누르면 해제한다.</summary>
    private void HandleStoneButtonClicked(ItemConfig stone)
    {
        if (!_auto.IsRunning && _canAttempt)
        {
            _manager.SetAppliedStone(_manager.AppliedStone == stone ? null : stone);
        }
    }

    /// <summary>수동 재련 후 목표가 현재 단계보다 낮아지지 않도록 조정한다.</summary>
    private void HandleRefinementButtonClicked()
    {
        if (!_auto.IsRunning && _manager.TryRefine())
        {
            _auto.SetTarget(_auto.TargetLevel);
            UpdateControls();
        }
    }

    /// <summary>목표를 현재 단계보다 높은 범위에서 한 단계 낮춘다.</summary>
    private void DecreaseTarget()
    {
        _auto.SetTarget(_auto.TargetLevel - 1);
        UpdateControls();
    }

    /// <summary>목표를 최고 단계 이내에서 한 단계 올린다.</summary>
    private void IncreaseTarget()
    {
        _auto.SetTarget(_auto.TargetLevel + 1);
        UpdateControls();
    }

    /// <summary>자동 재련 중에는 잔액과 관계없이 중지 입력을 우선 처리한다.</summary>
    private void ToggleAutoRefinement()
    {
        if (_auto.IsRunning)
        {
            _auto.Stop();
        }
        else if (_canAttempt && _canPay)
        {
            _auto.Start();
        }
        UpdateControls();
    }

    /// <summary>스테이지 전환 직후 최고 도달 기록으로 가격을 갱신한다.</summary>
    private void HandleStageChanged(int stage)
    {
        UpdateCost();
    }

    /// <summary>골드 변경으로 결제 가능 여부가 바뀐 경우에만 조작부를 갱신한다.</summary>
    private void HandleGoldChanged()
    {
        if (!_auto.IsRunning && _canPay != (_goldManager.CurrentGold >= _cost))
        {
            UpdateControls();
        }
    }

    /// <summary>수동과 자동이 공유하는 재련 한 번의 비용을 표시한다.</summary>
    private void UpdateCost()
    {
        _cost = _manager.RefineCost;
        _costText.text = _canAttempt ? $"{NumberFormatter.Format(_cost)} 골드" : "—";
        UpdateControls();
    }

    /// <summary>목표와 잔액에 맞춰 버튼을 잠그고 자동 재련 중에는 모든 재련석 선택을 막는다.</summary>
    private void UpdateControls()
    {
        bool running = _auto.IsRunning;
        _canPay = _goldManager.CurrentGold >= _cost;
        bool canStart = _canAttempt && _canPay && !running;
        _refinementButton.interactable = canStart;
        _decreaseTargetButton.interactable = !running && _auto.TargetLevel > _manager.CurrentLevel + 1;
        _increaseTargetButton.interactable = !running && _auto.TargetLevel < RefinementConfig.MaxLevel;
        _autoButton.interactable = running || (canStart && !_auto.TargetReached);
        UpdateStoneButtons();
        _targetText.text = $"+{_auto.TargetLevel}";
        _buttonText.text = _canAttempt ? "1회 재련" : "재련 종료";
        _autoButtonText.text = running ? "자동 중지" : "자동 재련";
        _statusText.text = GetStatusText();
        _buttonText.color = _refinementButton.interactable ? _manualTextColor : _disabledTextColor;
        _autoButtonText.color = _autoButton.interactable ? _autoTextColor : _disabledTextColor;
        bool insufficientGold = _canAttempt && !_canPay && !running && !_auto.TargetReached;
        _statusText.color = insufficientGold ? _insufficientGoldColor : _statusTextColor;
    }

    /// <summary>현재 진행 상태와 이번 자동 재련에서 실제로 시도한 횟수를 안내한다.</summary>
    private string GetStatusText()
    {
        if (_auto.IsRunning)
        {
            return $"진행 중 · {_auto.Attempts:N0}회";
        }
        if (_auto.TargetReached && _auto.Attempts > 0)
        {
            return $"목표 달성 · {_auto.Attempts:N0}회";
        }
        if (!_canAttempt)
        {
            return _manager.CurrentLevel == RefinementConfig.MaxLevel ? "최고 단계 달성" : "재련 불가";
        }
        if (!_canPay)
        {
            return _auto.Attempts > 0 ? $"골드 부족 · {_auto.Attempts:N0}회" : "골드 부족";
        }
        return _auto.Attempts > 0 ? $"중지 · {_auto.Attempts:N0}회" : "1회 비용";
    }

    /// <summary>인벤토리에서 수량이 바뀐 종류의 보유량과 사용 가능 여부만 갱신한다.</summary>
    private void HandleItemCountChanged(int itemId)
    {
        foreach (RefinementStoneSlot slot in _stoneSlots)
        {
            if (slot.Item != null && slot.Item.ItemId == itemId)
            {
                slot.UpdateDisplay(_manager, _canAttempt, _auto.IsRunning, _manualTextColor);
            }
        }
    }

    /// <summary>모든 재련석 칸에 현재 선택과 자동 재련 상태를 함께 반영한다.</summary>
    private void UpdateStoneButtons()
    {
        foreach (RefinementStoneSlot slot in _stoneSlots)
        {
            slot.UpdateDisplay(_manager, _canAttempt, _auto.IsRunning, _manualTextColor);
        }
    }

    /// <summary>현재 단계와 무기 배율, 각 재련석의 보유량과 선택한 종류를 반영한 실제 판정 확률을 표시한다.</summary>
    public void UpdateRefinementUI()
    {
        int level = _manager.CurrentLevel;
        bool hasRates = _manager.TryGetRefinementRates(level, out RefinementRates rates);
        _canAttempt = hasRates && level < RefinementConfig.MaxLevel;
        UpdateStoneButtons();
        _weaponIcon.sprite = _manager.GetCurrentWeaponImage();
        _weaponIcon.enabled = _weaponIcon.sprite != null;

        if (!_canAttempt)
        {
            _levelText.text = hasRates ? $"+{level} MAX" : "—";
            _attackMultiplierText.text = hasRates ? $"x{_manager.RefineValue:0.00}" : "—";
            _successRateText.text = "—";
            _maintainRateText.text = "—";
            _failureRateText.text = "—";
            _costText.text = "—";
            return;
        }

        _levelText.text = $"+{level} → <color=#80E5BD>+{level + 1}</color>";
        _attackMultiplierText.text = $"x{_manager.RefineValue:0.00} → <color=#80E5BD>x{_manager.NextRefineValue:0.00}</color>";
        _successRateText.text = $"{rates.SuccessRate:0.##}%";
        _maintainRateText.text = $"{rates.MaintainRate:0.##}%";
        _failureRateText.text = $"{rates.FailureRate:0.##}%";
    }
}

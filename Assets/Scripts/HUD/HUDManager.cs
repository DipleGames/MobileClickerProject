using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HUDManager : SingleTon<HUDManager>
{
    [SerializeField] private RectTransform _contentUIContainer;

    [Header("UI")]
    [FormerlySerializedAs("_scoreText")]
    [SerializeField] private TextMeshProUGUI _goldText; // 왼쪽 상단 첫 줄에 표시하는 보유 골드다.
    [SerializeField] private TextMeshProUGUI _tapDamageText; // 보유 골드 아래에 표시하는 기본 탭 피해다.
    [SerializeField] private TextMeshProUGUI _stageText;
    [SerializeField] private Slider _bossTimeSlider; // 보스전에서만 체력바 아래에 표시하는 남은 시간 비율이다.
    [SerializeField] private Image _background;
    [SerializeField] private Image _ground;

    private GoldManager _goldManager; // HUD에 표시할 잔액과 변경 알림을 제공한다.
    private PlayerStats _player; // 기본 탭 피해를 표시하고 공격력 변화를 구독할 용사 스탯이다.

    /// <summary>HUD를 열 때 잔액과 탭 피해를 표시하고 이후 변경을 구독한다.</summary>
    private void OnEnable()
    {
        _goldManager = GoldManager.Instance;
        _goldManager.OnGoldChanged += UpdateGoldUI;
        UpdateGoldUI();

        _player = StatManager.Instance.Player;
        _player.Attack.OnStatChanged += UpdateTapDamageUI;
        _player.AttackPenaltyChanged += UpdateTapDamageUI;
        UpdateTapDamageUI();
    }

    /// <summary>HUD를 닫을 때 잔액과 탭 피해 변경 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_goldManager != null)
        {
            _goldManager.OnGoldChanged -= UpdateGoldUI;
        }
        if (_player != null)
        {
            _player.Attack.OnStatChanged -= UpdateTapDamageUI;
            _player.AttackPenaltyChanged -= UpdateTapDamageUI;
        }
    }

    /// <summary>분노와 치명타를 제외한 탭 피해를 표시한다.</summary>
    private void UpdateTapDamageUI()
    {
        _tapDamageText.text = NumberFormatter.Format(_player.CalculateTapDamage());
    }

    /// <summary>정산이 끝난 보유 골드를 표시한다.</summary>
    private void UpdateGoldUI()
    {
        _goldText.text = NumberFormatter.Format(_goldManager.CurrentGold);
    }

    /// <summary>보스전의 남은 시간 비율을 슬라이더에 표시한다.</summary>
    public void UpdateBossTimerUI(float remainingRatio)
    {
        _bossTimeSlider.SetValueWithoutNotify(remainingRatio);
    }

    /// <summary>일반 전투의 스테이지 이름과 제한 시간 표시를 설정하고 배경을 맞춘다.</summary>
    public void UpdateStageUI(int currentStage, bool isBoss, StageRegion[] stageRegions)
    {
        _stageText.text = isBoss ? $"Boss {currentStage}" : $"STAGE {currentStage}";
        _stageText.color = isBoss ? Color.red : Color.yellow;
        _bossTimeSlider.gameObject.SetActive(isBoss);

        UpdateStageBackground(currentStage, stageRegions);
    }

    /// <summary>공격 대상이 없는 계층 입구도 해당 스테이지의 지역 배경과 지면을 사용한다.</summary>
    public void UpdateStageBackground(int currentStage, StageRegion[] stageRegions)
    {
        int regionIndex = ((currentStage - 1) / 10) % stageRegions.Length;
        _background.sprite = stageRegions[regionIndex].background;
        _ground.sprite = stageRegions[regionIndex].ground;
    }

    /// <summary>같은 지역에서 입구로 돌아오면 도전 이름과 제한 시간 표시를 지운다.</summary>
    public void ShowLayerGate(int stage)
    {
        _stageText.text = $"계층의 입구 {stage}";
        _stageText.color = Color.yellow;
        _bossTimeSlider.gameObject.SetActive(false);
        UpdateBossTimerUI(0f);
    }

    /// <summary>현재 지역을 유지한 채 계층 보스의 명패와 시간 바를 표시한다.</summary>
    public void ShowLayerBoss(string bossName)
    {
        _stageText.text = bossName;
        _stageText.color = Color.yellow;
        _bossTimeSlider.gameObject.SetActive(true);
    }

    /// <summary>
    /// 지정한 메뉴의 콘텐츠 패널이 열려 있는지 확인한다.
    /// </summary>
    public bool IsContentPanelOpen(int index)
    {
        return index >= 0 && index < _contentUIContainer.childCount && _contentUIContainer.GetChild(index).gameObject.activeSelf;
    }

    /// <summary>선택한 메뉴만 열고, 이미 열린 메뉴를 다시 누르면 닫는다.</summary>
    public void ShowContentPanelUI(int index)
    {
        bool open = !IsContentPanelOpen(index);
        for (int i = 0; i < _contentUIContainer.childCount; i++)
        {
            _contentUIContainer.GetChild(i).gameObject.SetActive(open && i == index);
        }
    }
}

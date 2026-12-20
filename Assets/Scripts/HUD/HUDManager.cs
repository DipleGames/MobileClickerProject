using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HUDManager : SingleTon<HUDManager>
{
    [SerializeField] private RectTransform _contentUIContainer;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI _scoreText; // 왼쪽 상단 첫 줄에 표시하는 보유 골드다.
    [SerializeField] private TextMeshProUGUI _tapDamageText; // 보유 골드 아래에 표시하는 기본 탭 피해다.
    [SerializeField] private TextMeshProUGUI _stageText;
    [SerializeField] private Slider _bossTimeSlider; // 보스전에서만 체력바 아래에 표시하는 남은 시간 비율이다.
    [SerializeField] private Image _background;
    [SerializeField] private Image _ground;

    private PlayerStats _player; // 기본 탭 피해를 표시하고 공격력 변화를 구독할 용사 스탯이다.

    /// <summary>공격력과 전투 중 약화를 구독하고 첫 화면에 현재 탭 피해를 표시한다.</summary>
    private void OnEnable()
    {
        _player = StatManager.Instance.Player;
        _player.Attack.OnStatChanged += UpdateTapDamageUI;
        _player.AttackPenaltyChanged += UpdateTapDamageUI;
        UpdateTapDamageUI();
    }

    /// <summary>HUD가 비활성화되면 공격력과 전투 중 약화 구독을 해제한다.</summary>
    private void OnDisable()
    {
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

    /// <summary>
    /// 현재 골드를 포맷하여 HUD에 표시한다.
    /// </summary>
    public void UpdateGoldUI(double currentScore)
    {
        _scoreText.text = $"{NumberFormatter.Format(currentScore)}";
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

    /// <summary>
    /// 버튼입력에 따라 컨텐츠 패널을 보여주는 메서드 
    /// </summary>
    public void ShowContentPanelUI(int index)
    {
        for (int i = 0; i < _contentUIContainer.childCount; i++)
        {
            bool active = i == index ? true : false;
            if (_contentUIContainer.GetChild(i).gameObject.activeSelf) // 만약 이미 켜져있는 패널인데 또 메뉴버튼입력이 들어오면 꺼버린다.
            {
                _contentUIContainer.GetChild(i).gameObject.SetActive(false);
                continue;
            }
            _contentUIContainer.GetChild(i).gameObject.SetActive(active);
        }
    }
}

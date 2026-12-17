using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HUDManager : SingleTon<HUDManager>
{
    [SerializeField] private RectTransform _contentUIContainer;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI _scoreText;
    [SerializeField] private TextMeshProUGUI _tapDamageText; // 체력바 아래에 표시하는 일반 탭 피해다.
    [SerializeField] private TextMeshProUGUI _stageText;
    [SerializeField] private GameObject _bossTimer;
    [SerializeField] private Image _background;
    [SerializeField] private Image _ground;
    public TextMeshProUGUI boss_timer_text;

    private PlayerStats _player; // 현재 공격력과 분노로 탭 피해를 계산할 용사 스탯이다.
    private float _lastRageMultiplier; // 마지막으로 탭 피해에 반영한 분노 배율이다.

    /// <summary>공격력 변경을 구독하고 첫 화면에 현재 탭 피해를 표시한다.</summary>
    private void OnEnable()
    {
        _player = StatManager.Instance.Player;
        _player.Attack.OnStatChanged += UpdateTapDamageUI;
        UpdateTapDamageUI();
    }

    /// <summary>HUD가 비활성화되면 공격력 변경 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_player != null)
        {
            _player.Attack.OnStatChanged -= UpdateTapDamageUI;
        }
    }

    /// <summary>터치와 자연 감소가 끝난 뒤 분노 배율이 달라졌을 때만 탭 피해를 갱신한다.</summary>
    private void LateUpdate()
    {
        if (_lastRageMultiplier != RageClickManager.Instance.RageGaugeMultiplier)
        {
            UpdateTapDamageUI();
        }
    }

    /// <summary>지금 탭하면 들어갈 피해를 치명타 없이 표시한다.</summary>
    private void UpdateTapDamageUI()
    {
        _lastRageMultiplier = RageClickManager.Instance.RageGaugeMultiplier;
        _tapDamageText.text = NumberFormatter.Format(_player.CalculateTapDamage(_lastRageMultiplier));
    }

    /// <summary>
    /// 현재 골드를 포맷하여 HUD에 표시한다.
    /// </summary>
    public void UpdateGoldUI(double currentScore)
    {
        _scoreText.text = $"{NumberFormatter.Format(currentScore)}";
    }

    /// <summary>
    /// 스테이지 종류에 맞춰 이름, 색상, 보스 타이머를 갱신한다.
    /// </summary>
    public void UpdateStageUI(int currentStage)
    {
        if (StageManager.Instance.CurrentMonster.currentMonsterData.isBoss)
        {
            _stageText.text = $"Boss {currentStage}";
            _stageText.color = Color.red;
            _bossTimer.SetActive(true);
        }
        else
        {
            _stageText.text = $"STAGE {currentStage}";
            _stageText.color = Color.yellow;
            _bossTimer.SetActive(false);
        }

        StageRegion[] stageRegions = StageManager.Instance.StageConfig.stageRegions;
        int regionIndex = ((currentStage - 1) / 10) % stageRegions.Length;

        _background.sprite = stageRegions[regionIndex].background;
        _ground.sprite = stageRegions[regionIndex].ground;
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

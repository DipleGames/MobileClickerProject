using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HUDManager : SingleTon<HUDManager>
{
    [SerializeField] private RectTransform _contentUIContainer;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI _scoreText;
    [SerializeField] private TextMeshProUGUI _stageText;
    [SerializeField] private GameObject _bossTimer;
    [SerializeField] private Image _background;
    [SerializeField] private Image _ground;
    public TextMeshProUGUI boss_timer_text;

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

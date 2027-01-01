using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class HUDManager : SingleTon<HUDManager>
{
    [SerializeField] private RectTransform _contentUIContainer; // 하단 메뉴에 대응하는 콘텐츠 패널의 부모다.
    [SerializeField] private ContentUnlockPresenter _contentUnlocks; // 이 전투 씬에서 콘텐츠 해금 알림을 순서대로 보여 준다.
    public ContentUnlockPresenter ContentUnlocks => _contentUnlocks;
    internal event System.Action ContentPanelChanged; // 하단 메뉴의 열기·전환·닫기가 끝난 뒤 알린다.

    [Header("UI")]
    [FormerlySerializedAs("_scoreText")]
    [SerializeField] private TextMeshProUGUI _goldText; // 상단 전투 정보 바 왼쪽에 표시하는 보유 골드다.
    [SerializeField] private TextMeshProUGUI _tapDamageText; // 상단 전투 정보 바 오른쪽에 표시하는 기본 탭 피해다.
    [SerializeField] private TextMeshProUGUI _stageText; // 스테이지 번호와 계층 입구, 보스 이름을 표시하는 공용 명패다.
    [SerializeField] private Slider _bossTimeSlider; // 보스전에서만 체력바 아래에 표시하는 남은 시간 비율이다.
    [SerializeField] private Image _background;
    [SerializeField] private Image _ground;

    private static readonly VertexGradient _bossGradient = new(
        new Color32(255, 219, 156, 255), new Color32(255, 219, 156, 255),
        new Color32(255, 65, 54, 255), new Color32(255, 65, 54, 255)); // 두 보스전에 공통으로 쓰는 밝은 금색에서 붉은색으로 이어지는 그라데이션이다.
    private VertexGradient? _stageGradient; // 보스전 종료 시 복원할 씬의 기본 그라데이션이다.
    private GoldManager _goldManager; // HUD에 표시할 잔액과 변경 알림을 제공한다.
    private PlayerStats _player; // 기본 탭 피해를 표시하고 공격력 변화를 구독할 용사 스탯이다.

    /// <summary>HUD를 열 때 잔액과 탭 피해를 표시하고 공격력과 전투 중 보정 변화를 구독한다.</summary>
    private void OnEnable()
    {
        _goldManager = GoldManager.Instance;
        _goldManager.OnGoldChanged += UpdateGoldUI;
        UpdateGoldUI();

        _player = StatManager.Instance.Player;
        _player.Attack.OnStatChanged += UpdateTapDamageUI;
        _player.TapDamageModifierChanged += UpdateTapDamageUI;
        UpdateTapDamageUI();
    }

    /// <summary>HUD를 닫을 때 잔액과 공격력, 탭 피해 보정 변경 구독을 해제한다.</summary>
    private void OnDisable()
    {
        if (_goldManager != null)
        {
            _goldManager.OnGoldChanged -= UpdateGoldUI;
        }
        if (_player != null)
        {
            _player.Attack.OnStatChanged -= UpdateTapDamageUI;
            _player.TapDamageModifierChanged -= UpdateTapDamageUI;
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

    /// <summary>시간 초과 명패에서 기존 보스 타이머와 같은 모래시계를 사용하도록 아이콘을 제공한다.</summary>
    public Image GetBossTimerIcon()
    {
        Transform icon = _bossTimeSlider.transform.Find("hourglass_Icon");
        return icon != null ? icon.GetComponent<Image>() : null;
    }

    /// <summary>명패에 이름을 표시하고 보스전 여부에 따라 글자 그라데이션과 제한 시간 표시를 전환한다.</summary>
    private void SetStageHeader(string title, bool isBoss)
    {
        _stageGradient ??= _stageText.colorGradient;
        _stageText.text = title;
        _stageText.colorGradient = isBoss ? _bossGradient : _stageGradient.Value;
        _bossTimeSlider.gameObject.SetActive(isBoss);
    }

    /// <summary>스테이지 번호와 보스 여부에 맞춰 명패와 배경을 갱신한다.</summary>
    public void UpdateStageUI(int currentStage, bool isBoss, StageRegion[] stageRegions)
    {
        SetStageHeader(isBoss ? $"BOSS {currentStage}" : $"STAGE {currentStage}", isBoss);
        UpdateStageBackground(currentStage, stageRegions);
    }

    /// <summary>공격 대상이 없는 계층 입구도 해당 스테이지의 지역 배경과 지면을 사용한다.</summary>
    public void UpdateStageBackground(int currentStage, StageRegion[] stageRegions)
    {
        int regionIndex = ((currentStage - 1) / 10) % stageRegions.Length;
        _background.sprite = stageRegions[regionIndex].background;
        _ground.sprite = stageRegions[regionIndex].ground;
    }

    /// <summary>계층 입구 이름을 금색으로 표시하고 도전 제한 시간을 초기화한다.</summary>
    public void ShowLayerGate(int stage)
    {
        SetStageHeader($"계층의 입구 {stage}", false);
        UpdateBossTimerUI(0f);
    }

    /// <summary>현재 지역을 유지한 채 계층 보스 이름을 보스전 그라데이션으로 표시하고 시간 바를 켠다.</summary>
    public void ShowLayerBoss(string bossName)
    {
        SetStageHeader(bossName, true);
    }

    /// <summary>
    /// 지정한 메뉴의 콘텐츠 패널이 열려 있는지 확인한다.
    /// </summary>
    public bool IsContentPanelOpen(int index)
    {
        return index >= 0 && index < _contentUIContainer.childCount && _contentUIContainer.GetChild(index).gameObject.activeSelf;
    }

    /// <summary>하단 메뉴에서 전장 위를 가리는 콘텐츠 패널이 하나라도 열려 있는지 확인한다.</summary>
    internal bool HasOpenContentPanel()
    {
        for (int i = 0; i < _contentUIContainer.childCount; i++)
        {
            if (IsContentPanelOpen(i))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>같은 메뉴를 다시 누르면 닫고, 모든 패널의 전환이 끝난 뒤 한 번만 알린다.</summary>
    public void ShowContentPanelUI(int index)
    {
        bool open = !IsContentPanelOpen(index);
        for (int i = 0; i < _contentUIContainer.childCount; i++)
        {
            _contentUIContainer.GetChild(i).gameObject.SetActive(open && i == index);
        }
        ContentPanelChanged?.Invoke();
    }
}

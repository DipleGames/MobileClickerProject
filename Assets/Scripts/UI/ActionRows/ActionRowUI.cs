using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public enum ActionRowTone
{
    Upgrade,
    Purchase
}

public class ActionRowUI : MonoBehaviour
{
    [SerializeField] private Image _icon; // 행의 기능 아이콘이다.
    [SerializeField] private TextMeshProUGUI _title; // 이름과 레벨 표시다.
    [SerializeField] private TextMeshProUGUI _detail; // 현재 수치 또는 상태 표시다.
    [SerializeField] private Button _actionButton; // 동작 연결을 위한 버튼이다.
    [SerializeField] private Image _actionBackground; // 동작 버튼 배경이다.
    [SerializeField] private TextMeshProUGUI _actionLabel; // 강화 또는 습득 문구다.
    [SerializeField] private TextMeshProUGUI _cost; // 비용 또는 최대 상태 표시다.
    [SerializeField] private Image _costIcon; // 골드 사용 행에서 표시할 통화 아이콘이다.
    [SerializeField] private Color _upgradeColor = new Color32(64, 85, 55, 255); // 강화 버튼 배경색이다.
    [SerializeField] private Color _purchaseColor = new Color32(118, 93, 42, 255); // 습득 버튼 배경색이다.
    [SerializeField] private Color _lockedButtonColor; // 잠긴 행의 버튼 배경색이다.
    [SerializeField] private Color _lockedIconColor; // 잠긴 행의 아이콘에 곱할 색이다.
    [SerializeField] private Color _lockedTitleColor; // 잠긴 행의 이름 색이다.
    [SerializeField] private Color _detailColor = new Color32(195, 196, 200, 255); // 기본 보조 문구 색이다.
    [SerializeField] private Color _highlightColor = new Color32(170, 205, 126, 255); // 강조 상태 색이다.
    [SerializeField] private Color _mutedColor = new Color32(139, 143, 153, 255); // 미습득 상태 색이다.
    [SerializeField] private Color _levelColor = new Color32(185, 180, 166, 255); // 레벨 글자 색이다.
    [SerializeField, Range(30, 100)] private int _levelSizePercent = 65; // 이름 대비 레벨 글자 크기다.

    [Header("Stat Progress")]
    [SerializeField] private TextMeshProUGUI _statLevel; // 강화 행에만 보이는 레벨 표시다.
    [SerializeField] private Image _progressTrack; // 최대 레벨이 있는 행의 진행도 배경이다.
    [SerializeField] private Image _progressFill; // 현재 레벨만큼 채우는 진행 막대다.
    [FormerlySerializedAs("_maxLabel")]
    [SerializeField] private TextMeshProUGUI _centerLabel; // 프리팹에 지정한 강화 완료 또는 잠금 문구다.

    private bool _isLocked; // 잠금 표시로 전환할 때만 원래 색을 보관한다.
    private Color _originalIconColor; // 잠금 해제 시 복원할 아이콘 색이다.
    private Color _originalTitleColor; // 잠금 해제 시 복원할 이름 색이다.

    public Button ActionButton => _actionButton;

    /// <summary>수치 변화와 결제 문구를 표시하고 최대 레벨이면 버튼 중앙에 완료 문구를 표시한다.</summary>
    public void SetStatDisplay(string title, int level, int limit, string current, string next,
        string actionLabel, string cost, bool interactable)
    {
        bool complete = next == null;
        bool capped = limit > 0;
        _title.text = title;
        _detail.color = Color.white;
        _detail.text = complete ? $"<color=#FFDB84>{current}</color>" :
            $"<color=#D6D3CE>{current}</color>  <color=#B79763>→</color>  <color=#83EBD3>{next}</color>";

        _statLevel.gameObject.SetActive(true);
        _statLevel.text = capped ? $"{level} <color=#AD9472>/</color> {limit}" : $"Lv.{level}";
        _statLevel.color = capped ? new Color32(255, 219, 132, 255) : new Color32(144, 221, 237, 255);
        _progressTrack.gameObject.SetActive(capped);
        if (capped)
        {
            _progressFill.rectTransform.anchorMax = new Vector2((float)level / limit, 1f);
            _progressFill.color = complete ? new Color32(255, 218, 115, 255) : new Color32(77, 210, 185, 255);
        }

        SetAction(actionLabel, cost, interactable && !complete, showCurrencyIcon: !complete);
        SetCenteredLabel(complete);
        if (complete)
        {
            _actionBackground.color = new Color32(119, 116, 105, 255);
        }
    }

    /// <summary>
    /// 기능 아이콘을 설정한다.
    /// </summary>
    public void SetIcon(Sprite icon)
    {
        _icon.sprite = icon;
    }

    /// <summary>
    /// 공통 형식으로 이름을 표시하고 레벨이 지정된 행에만 레벨을 붙인다.
    /// </summary>
    public void SetHeader(string title, int level = -1)
    {
        _title.text = level < 0 ? title : title + " <size=" + _levelSizePercent + "%><color=#" + ColorUtility.ToHtmlStringRGB(_levelColor) + ">Lv." + level + "</color></size>";
    }

    /// <summary>
    /// 현재 수치 또는 상태를 공통 색상으로 표시한다.
    /// </summary>
    public void SetDetail(string detail, bool highlighted = false, bool muted = false)
    {
        _detail.text = detail;
        _detail.color = highlighted ? _highlightColor : muted ? _mutedColor : _detailColor;
    }

    /// <summary>
    /// 잠금 표시를 해제하고 동작 문구, 보조 값, 통화 아이콘과 버튼 상태를 갱신한다.
    /// </summary>
    public void SetAction(string label, string cost, bool interactable, ActionRowTone tone = ActionRowTone.Upgrade, bool showCurrencyIcon = true)
    {
        _actionLabel.text = label;
        _cost.text = cost;
        _actionButton.interactable = interactable;
        SetLockedAppearance(false);
        _actionBackground.color = tone == ActionRowTone.Purchase ? _purchaseColor : _upgradeColor;
        if (_costIcon != null)
        {
            _costIcon.enabled = showCurrencyIcon;
        }
    }

    /// <summary>버튼을 비활성화하고 프리팹에 배치한 잠금 아이콘과 문구를 표시한다.</summary>
    public void ShowLockedAction()
    {
        _actionButton.interactable = false;
        _actionBackground.color = _lockedButtonColor;
        SetLockedAppearance(true);
    }

    /// <summary>동작과 비용을 두 줄로 표시하거나 중앙 문구 한 줄만 표시한다.</summary>
    private void SetCenteredLabel(bool visible)
    {
        _actionLabel.enabled = !visible;
        _cost.enabled = !visible;
        _centerLabel.gameObject.SetActive(visible);
        if (visible && _costIcon != null)
        {
            _costIcon.enabled = false;
        }
    }

    /// <summary>잠금 상태에 맞게 중앙 문구와 아이콘, 이름의 색을 전환한다.</summary>
    private void SetLockedAppearance(bool locked)
    {
        if (_isLocked == locked)
        {
            return;
        }

        _isLocked = locked;
        SetCenteredLabel(locked);
        if (locked)
        {
            _originalIconColor = _icon.color;
            _originalTitleColor = _title.color;
            _icon.color = _lockedIconColor;
            _title.color = _lockedTitleColor;
            return;
        }

        _icon.color = _originalIconColor;
        _title.color = _originalTitleColor;
    }

    /// <summary>
    /// 버튼의 비용 또는 남은 시간만 갱신한다.
    /// </summary>
    public void SetSecondaryText(string text)
    {
        _cost.text = text;
    }
}

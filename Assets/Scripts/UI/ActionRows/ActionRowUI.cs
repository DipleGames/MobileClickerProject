using TMPro;
using UnityEngine;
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
    [SerializeField] private Color _detailColor = new Color32(195, 196, 200, 255); // 기본 보조 문구 색이다.
    [SerializeField] private Color _highlightColor = new Color32(170, 205, 126, 255); // 강조 상태 색이다.
    [SerializeField] private Color _mutedColor = new Color32(139, 143, 153, 255); // 미습득 상태 색이다.
    [SerializeField] private Color _levelColor = new Color32(185, 180, 166, 255); // 레벨 글자 색이다.
    [SerializeField, Range(30, 100)] private int _levelSizePercent = 65; // 이름 대비 레벨 글자 크기다.

    public Button ActionButton => _actionButton;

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
    /// 기능별 동작과 보조 값, 통화 아이콘 및 버튼 활성 상태를 표시한다.
    /// </summary>
    public void SetAction(string label, string cost, bool interactable, ActionRowTone tone = ActionRowTone.Upgrade, bool showCurrencyIcon = true)
    {
        _actionLabel.text = label;
        _cost.text = cost;
        _actionButton.interactable = interactable;
        _actionBackground.color = tone == ActionRowTone.Purchase ? _purchaseColor : _upgradeColor;
        if (_costIcon != null)
        {
            _costIcon.enabled = showCurrencyIcon;
        }
    }

    /// <summary>
    /// 버튼의 비용 또는 남은 시간만 갱신한다.
    /// </summary>
    public void SetSecondaryText(string text)
    {
        _cost.text = text;
    }
}

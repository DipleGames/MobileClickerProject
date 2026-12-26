using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>용사와 정령 탭이 공유하는 강화 단위를 선택하고 강화 패널에 표시한다.</summary>
public sealed class StatUpgradePopup : Popup
{
    [FormerlySerializedAs("_playerLabel")]
    [SerializeField] private TextMeshProUGUI _modeLabel; // 강화 패널 상단의 공통 강화 단위다.
    [SerializeField] private Image _singleOption; // 한 번에 한 단계씩 올리는 선택지다.
    [SerializeField] private Image _tenOption; // 한 번에 최대 열 단계까지 올리는 선택지다.
    [SerializeField] private Image _maxOption; // 보유 골드로 가능한 만큼 올리는 선택지다.
    [SerializeField] private Color _selectedColor; // 현재 선택한 버튼의 배경색이다.
    [SerializeField] private Color _normalColor; // 선택하지 않은 버튼의 배경색이다.

    public StatUpgradeMode Mode { get; private set; } = StatUpgradeMode.Single;
    public event Action ModeChanged; // 각 강화 행에서 예상 수치와 합계 비용을 갱신한다.

    /// <summary>새 게임 화면에서는 항상 한 단계 강화로 시작한다.</summary>
    private void Awake()
    {
        UpdateSelection();
    }

    /// <summary>기존 한 단계 강화를 선택한다.</summary>
    public void SelectSingle()
    {
        SelectMode(StatUpgradeMode.Single);
    }

    /// <summary>잔액과 상한에 따라 최대 열 단계까지 강화한다.</summary>
    public void SelectTen()
    {
        SelectMode(StatUpgradeMode.Ten);
    }

    /// <summary>현재 잔액으로 가능한 최대 단계를 선택한다.</summary>
    public void SelectMax()
    {
        SelectMode(StatUpgradeMode.Max);
    }

    /// <summary>선택한 단위가 바뀐 경우에만 두 탭의 강화 행에 알리고 팝업을 닫는다.</summary>
    private void SelectMode(StatUpgradeMode mode)
    {
        if (Mode != mode)
        {
            Mode = mode;
            UpdateSelection();
            ModeChanged?.Invoke();
        }
        Close();
    }

    /// <summary>상단에는 강화 단위를 짧게 표시하고 팝업에서 같은 선택지를 강조한다.</summary>
    private void UpdateSelection()
    {
        string label = Mode switch
        {
            StatUpgradeMode.Ten => "×10",
            StatUpgradeMode.Max => "MAX",
            _ => "×1"
        };
        _modeLabel.text = label;
        _singleOption.color = Mode == StatUpgradeMode.Single ? _selectedColor : _normalColor;
        _tenOption.color = Mode == StatUpgradeMode.Ten ? _selectedColor : _normalColor;
        _maxOption.color = Mode == StatUpgradeMode.Max ? _selectedColor : _normalColor;
    }
}

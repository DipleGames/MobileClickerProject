using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>용사와 정령이 공유하는 강화 단위를 선택하고 두 메뉴에 현재 선택을 표시한다.</summary>
public sealed class StatUpgradePopup : Popup
{
    [SerializeField] private TextMeshProUGUI _playerLabel; // 용사 메뉴에서 보이는 강화 단위다.
    [SerializeField] private TextMeshProUGUI _spiritLabel; // 정령 메뉴에서 보이는 강화 단위다.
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

    /// <summary>선택한 단위가 바뀐 경우에만 두 메뉴를 갱신한 뒤 팝업을 닫는다.</summary>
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

    /// <summary>두 메뉴의 버튼 문구와 팝업에서 강조할 선택지를 맞춘다.</summary>
    private void UpdateSelection()
    {
        string label = Mode switch
        {
            StatUpgradeMode.Ten => "10단계 강화",
            StatUpgradeMode.Max => "최대 강화",
            _ => "1회 강화"
        };
        _playerLabel.text = label;
        _spiritLabel.text = label;
        _singleOption.color = Mode == StatUpgradeMode.Single ? _selectedColor : _normalColor;
        _tenOption.color = Mode == StatUpgradeMode.Ten ? _selectedColor : _normalColor;
        _maxOption.color = Mode == StatUpgradeMode.Max ? _selectedColor : _normalColor;
    }
}

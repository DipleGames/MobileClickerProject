using System;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>용사와 정령 탭이 공유하는 강화 단위를 선택하고 강화 패널에 표시한다.</summary>
public sealed class StatUpgradePopup : Popup
{
    [Serializable]
    private sealed class ModeOption
    {
        [SerializeField] private Image _background; // 선택 여부에 따라 교체할 공용 버튼 배경이다.
        [SerializeField] private TMP_Text _amount; // 강화 단위 이름이다.
        [SerializeField] private GameObject _check; // 선택한 항목에만 보이는 금색 체크다.

        /// <summary>선택한 단위의 배경과 글자색을 바꾸고 체크 표시를 갱신한다.</summary>
        public void SetSelected(bool selected, Sprite selectedSprite, Sprite normalSprite)
        {
            _background.sprite = selected ? selectedSprite : normalSprite;
            _amount.color = selected ? new Color32(255, 210, 121, 255) : new Color32(255, 240, 205, 255);
            _check.SetActive(selected);
        }
    }

    [FormerlySerializedAs("_playerLabel")]
    [SerializeField] private TextMeshProUGUI _modeLabel; // 강화 패널 상단의 공통 강화 단위다.
    [SerializeField] private ModeOption _singleOption; // 한 번에 한 단계씩 올리는 선택지다.
    [SerializeField] private ModeOption _tenOption; // 한 번에 최대 열 단계까지 올리는 선택지다.
    [SerializeField] private ModeOption _maxOption; // 보유 골드로 가능한 만큼 올리는 선택지다.
    [SerializeField] private Sprite _selectedSprite; // 선택한 단위에 쓰는 갈색 배경이다.
    [SerializeField] private Sprite _normalSprite; // 선택하지 않은 단위에 쓰는 남색 배경이다.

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

    /// <summary>강화 패널 상단의 단위와 팝업 세 항목의 배경 및 체크를 같은 선택 상태로 맞춘다.</summary>
    private void UpdateSelection()
    {
        string label = Mode switch
        {
            StatUpgradeMode.Ten => "×10",
            StatUpgradeMode.Max => "MAX",
            _ => "×1"
        };
        _modeLabel.text = label;
        _singleOption.SetSelected(Mode == StatUpgradeMode.Single, _selectedSprite, _normalSprite);
        _tenOption.SetSelected(Mode == StatUpgradeMode.Ten, _selectedSprite, _normalSprite);
        _maxOption.SetSelected(Mode == StatUpgradeMode.Max, _selectedSprite, _normalSprite);
    }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>펼친 도감에서 현재 정렬 기준을 보여 주고 선택과 바깥 터치를 처리한다.</summary>
[Serializable]
internal sealed class ArtifactSortMenu
{
    [Serializable]
    private struct Option
    {
        public ArtifactSortOrder order; // 하이라키 순서와 독립된 정렬 기준이다.
        public Button button; // 정렬 기준을 선택하는 항목이다.
        public TMP_Text label; // 정렬 이름과 선택 상태를 표시한다.
    }

    [SerializeField] private Button _open; // 필터 오른쪽의 정렬 버튼이다.
    [SerializeField] private TMP_Text _caption; // 현재 탭에서 실제로 적용한 정렬 기준이다.
    [SerializeField] private GameObject _dropdown; // 정렬 항목과 바깥 터치 영역이다.
    [SerializeField] private Button _dismiss; // 뒤쪽 슬롯을 선택하지 않고 목록만 닫는다.
    [SerializeField] private Option[] _options; // 도감순, 두 등급순, 능력치순이다.

    /// <summary>열기와 닫기, 선택 동작을 도감이 생성될 때 한 번만 연결한다.</summary>
    internal void Initialize(Action<ArtifactSortOrder> select, ScrollRect scroll)
    {
        _open.onClick.AddListener(() =>
        {
            scroll.StopMovement();
            _dropdown.SetActive(true);
        });
        _dismiss.onClick.AddListener(Close);
        foreach (Option option in _options)
        {
            option.button.onClick.AddListener(() => select(option.order));
        }
        Close();
    }

    /// <summary>현재 기준을 강조하고 미획득 탭에서는 두 등급 항목의 입력을 막는다.</summary>
    internal void Refresh(ArtifactSortOrder order, bool allowRarity)
    {
        foreach (Option option in _options)
        {
            bool selected = option.order == order;
            bool enabled = allowRarity || !ArtifactSorter.UsesRarity(option.order);
            option.button.interactable = enabled;
            option.button.image.color = selected ? Color.white : new Color32(122, 112, 145, 255);
            option.label.color = !enabled ? new Color32(130, 119, 141, 255)
                : selected ? new Color32(255, 219, 133, 255) : new Color32(238, 225, 246, 255);
            if (selected)
            {
                _caption.text = option.label.text + "  <size=70%>▼</size>";
            }
        }
    }

    /// <summary>선택한 정렬 기준을 유지하면서 열려 있는 목록만 닫는다.</summary>
    internal void Close()
    {
        _dropdown.SetActive(false);
    }
}

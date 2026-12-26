using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비의 가방 버튼에서 선택된 계정의 아이템과 보유 수량을 읽기 전용으로 표시한다.</summary>
public sealed class InventoryPopup : Popup
{
    [SerializeField] private Button _openButton; // 로비 설정 아래에서 가방을 여는 버튼이다.
    [SerializeField] private Button _backdrop; // 창 바깥을 눌러 가방을 닫는다.
    [SerializeField] private Button _closeButton; // 가방 하단의 닫기 버튼이다.
    [SerializeField] private RectTransform _panel; // 내용에 맞춰 높이를 조정하는 배경이다.
    [SerializeField] private ScrollRect _itemList; // 표시 범위를 넘는 아이템을 세로로 넘겨 본다.
    [SerializeField] private GridLayoutGroup _grid; // 한 줄에 배치할 슬롯 수와 크기 및 간격이다.
    [SerializeField] private InventoryItemSlot _template; // 에디터에서 지정하는 비활성 아이템 슬롯 원본이다.
    [SerializeField, Min(1)] private int _visibleRows = 4; // 스크롤 없이 한 번에 볼 최대 행 수다.

    private readonly List<InventoryItemSlot> _slots = new(); // 처음 가방을 열 때 한 번 만들고 다시 쓰는 슬롯이다.
    private List<ItemSaveData> _items; // 현재 선택된 저장본의 보유량이며 계정 전환 중에는 비운다.

    /// <summary>로비의 가방 버튼과 두 닫기 입력을 연결하고 저장 선택 전에는 진입을 막는다.</summary>
    private void OnEnable()
    {
        _openButton.onClick.AddListener(Open);
        _backdrop.onClick.AddListener(Close);
        _closeButton.onClick.AddListener(Close);
        _openButton.interactable = _items != null;
    }

    /// <summary>로비를 떠날 때 입력 구독을 해제하고 열려 있는 가방을 닫는다.</summary>
    private void OnDisable()
    {
        _openButton.onClick.RemoveListener(Open);
        _backdrop.onClick.RemoveListener(Close);
        _closeButton.onClick.RemoveListener(Close);
        if (overlay.activeSelf)
        {
            Close();
        }
    }

    /// <summary>보상 저장 직후 보유량을 갱신하고 계정 변경 시 가방을 닫고 버튼을 잠근다.</summary>
    internal void SetItems(List<ItemSaveData> items)
    {
        _items = items;
        _openButton.interactable = items != null;
        if (!overlay.activeSelf)
        {
            return;
        }
        if (items == null)
        {
            Close();
            return;
        }
        UpdateCounts();
    }

    /// <summary>유효한 저장본이 있을 때 최신 보유량으로 목록을 맨 위에서부터 표시한다.</summary>
    public override void Open()
    {
        if (_items == null || overlay.activeSelf)
        {
            return;
        }
        if (_slots.Count == 0)
        {
            CreateItemSlots();
        }
        UpdateCounts();
        _itemList.StopMovement();
        _itemList.content.anchoredPosition = Vector2.zero;
        base.Open();
    }

    /// <summary>등록된 아이템을 ID 순서로 배치하고 머리말과 버튼 영역을 유지하며 목록 높이를 정한다.</summary>
    private void CreateItemSlots()
    {
        foreach (ItemConfig item in ItemCatalog.GetItems())
        {
            InventoryItemSlot slot = Instantiate(_template, _grid.transform);
            slot.SetItem(item);
            slot.gameObject.SetActive(true);
            _slots.Add(slot);
        }

        int rows = Mathf.Clamp(Mathf.CeilToInt((float)_slots.Count / _grid.constraintCount), 1, _visibleRows);
        float height = rows * _grid.cellSize.y + (rows - 1) * _grid.spacing.y;
        _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - _itemList.viewport.sizeDelta.y);
    }

    /// <summary>저장 ID로 현재 수량을 읽고 보유하지 않은 아이템은 0개로 표시한다.</summary>
    private void UpdateCounts()
    {
        foreach (InventoryItemSlot slot in _slots)
        {
            slot.SetCount(ItemSaveData.GetCount(_items, slot.ItemId));
        }
    }
}

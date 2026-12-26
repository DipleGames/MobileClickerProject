using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>가방에서 아이템 한 종류의 설명과 현재 보유한 수량을 표시한다.</summary>
public sealed class InventoryItemSlot : MonoBehaviour
{
    [SerializeField] private Image _icon; // 아이템 정의에 등록된 그림이다.
    [SerializeField] private TMP_Text _itemName; // 재료나 소비 아이템의 표시 이름이다.
    [SerializeField] private TMP_Text _description; // 아이템 설정에서 관리하는 용도와 효과 설명이다.
    [SerializeField] private TMP_Text _count; // 현재 프로필의 보유 개수다.

    internal int ItemId { get; private set; }

    /// <summary>슬롯을 만들 때 한 번만 아이템의 ID, 아이콘, 이름과 설명을 연결한다.</summary>
    internal void SetItem(ItemConfig item)
    {
        ItemId = item.ItemId;
        _icon.sprite = item.Icon;
        _itemName.text = item.DisplayName;
        _description.text = item.Description;
    }

    /// <summary>저장 목록에 없는 아이템도 0개로 표시한다.</summary>
    internal void SetCount(int count)
    {
        _count.text = $"{count:N0}개";
    }
}

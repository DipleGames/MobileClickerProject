using System;
using System.Collections.Generic;

/// <summary>한 프로필의 아이템 수량을 관리한다. 로비 지급과 재련 정산은 각 기능의 저장 시점을 따른다.</summary>
public sealed class Inventory
{
    private readonly Dictionary<int, int> _counts = new(); // 설정이 일시적으로 빠진 ID도 원래 수량을 유지한다.
    private bool _usingItem; // 효과에서 발생한 이벤트가 아이템을 다시 사용하는 것을 막는다.

    public event Action<int> CountChanged; // 수량이 변경된 아이템 ID를 알린다.
    public IEnumerable<int> OwnedItemIds => _counts.Keys;

    /// <summary>저장 시점에 남아 있던 모든 수량을 현재 프로필의 인벤토리로 복원한다.</summary>
    internal void RestoreItems(List<ItemSaveData> items)
    {
        _counts.Clear();
        foreach (ItemSaveData item in items)
        {
            _counts.Add(item.itemId, item.count);
        }
    }

    /// <summary>저장이 끝난 아이템의 확정 수량을 그대로 반영하고 별도 저장 요청 없이 변경을 알린다.</summary>
    internal void ApplySavedCount(List<ItemSaveData> items, int itemId)
    {
        SetCount(itemId, ItemSaveData.GetCount(items, itemId));
    }

    /// <summary>보유하지 않은 아이템은 0개로 조회한다.</summary>
    public int GetCount(int itemId)
    {
        return _counts.TryGetValue(itemId, out int count) ? count : 0;
    }

    /// <summary>전투 중 등록된 아이템을 지급하고 진행 저장을 요청한다.</summary>
    public bool TryAdd(int itemId, int amount)
    {
        if (!ItemCatalog.TryGetItem(itemId, out _) || !TryStore(itemId, amount))
        {
            return false;
        }
        SaveDataChanges.Notify();
        return true;
    }

    /// <summary>로비 출석처럼 호출자가 직접 저장할 때 수량만 늘린다.</summary>
    internal bool TryStore(int itemId, int amount)
    {
        int count = GetCount(itemId);
        if (itemId <= 0 || amount <= 0 || count > int.MaxValue - amount)
        {
            return false;
        }
        SetCount(itemId, count + amount);
        return true;
    }

    /// <summary>재련처럼 다른 비용과 함께 정산한 재료만 차감한다.</summary>
    internal bool TryConsume(int itemId, int amount)
    {
        int count = GetCount(itemId);
        if (amount <= 0 || amount > count)
        {
            return false;
        }
        SetCount(itemId, count - amount);
        return true;
    }

#if UNITY_EDITOR
    /// <summary>개발자 설정에서 수량을 지정한다. 화면과 적용 상태를 갱신한 뒤 호출자가 저장한다.</summary>
    internal bool TrySetCountForEditor(int itemId, int count)
    {
        if (itemId <= 0 || count < 0 || count == GetCount(itemId))
        {
            return false;
        }
        SetCount(itemId, count);
        return true;
    }
#endif

    /// <summary>직접 소비할 수 있는 효과가 성공했을 때만 한 개를 차감하고 저장을 요청한다.</summary>
    public bool TryUse(int itemId)
    {
        if (_usingItem || GetCount(itemId) == 0 || !ItemCatalog.TryGetItem(itemId, out ItemConfig item) ||
            item.Type != ItemType.Consumable || !(item.Effect is IConsumableEffect effect))
        {
            return false;
        }

        _usingItem = true;
        try
        {
            if (!effect.TryApply())
            {
                return false;
            }
            TryConsume(itemId, 1);
            SaveDataChanges.Notify();
            return true;
        }
        finally
        {
            _usingItem = false;
        }
    }

    /// <summary>수량을 반영하고 소진된 항목은 보유 목록에서 제거한다.</summary>
    private void SetCount(int itemId, int count)
    {
        if (count == 0)
        {
            _counts.Remove(itemId);
        }
        else
        {
            _counts[itemId] = count;
        }
        CountChanged?.Invoke(itemId);
    }

    /// <summary>변경 순서와 관계없이 고정 ID 순으로 저장할 수량 목록을 만든다.</summary>
    public List<ItemSaveData> GetSaveData()
    {
        List<ItemSaveData> items = new(_counts.Count);
        foreach (var entry in _counts)
        {
            items.Add(new ItemSaveData { itemId = entry.Key, count = entry.Value });
        }
        items.Sort((a, b) => a.itemId.CompareTo(b.itemId));
        return items;
    }
}

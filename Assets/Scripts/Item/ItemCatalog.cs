using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Resources/Items 아래의 정의를 저장 ID로 조회한다. 중복 ID는 어느 쪽에도 지급하지 않는다.</summary>
public static class ItemCatalog
{
    private static Dictionary<int, ItemConfig> _items; // 현재 플레이에서 한 번만 읽는 아이템 정의 목록이다.

    /// <summary>도메인 재로드를 끈 에디터에서도 플레이를 시작할 때 정의를 새로 읽도록 한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearCache()
    {
        _items = null;
    }

    /// <summary>유일하고 유효한 설정만 반환한다. 누락된 정의의 저장 수량은 인벤토리에 남긴다.</summary>
    public static bool TryGetItem(int itemId, out ItemConfig item)
    {
        LoadItems();
        return _items.TryGetValue(itemId, out item) && item != null && item.IsValid;
    }

    /// <summary>중복되거나 유효하지 않은 설정을 제외하고 보유 목록에 표시할 아이템을 ID 순서로 반환한다.</summary>
    public static IEnumerable<ItemConfig> GetItems()
    {
        LoadItems();
        return _items.Values.Where(item => item != null && item.IsValid).OrderBy(item => item.ItemId);
    }

    /// <summary>단일 조회와 목록 조회가 같은 아이템 정의와 중복 ID 판정을 사용하도록 한 번만 읽는다.</summary>
    private static void LoadItems()
    {
        if (_items != null)
        {
            return;
        }

        _items = new Dictionary<int, ItemConfig>();
        foreach (ItemConfig config in Resources.LoadAll<ItemConfig>("Items"))
        {
            if (!_items.TryAdd(config.ItemId, config))
            {
                _items[config.ItemId] = null;
                Debug.LogError($"아이템 ID가 중복되었습니다. ID {config.ItemId}", config);
            }
            else if (!config.IsValid)
            {
                Debug.LogError($"아이템 설정을 확인해주세요. {config.name}", config);
            }
        }
    }
}

using System;
using System.Collections.Generic;

/// <summary>설정 에셋과 독립적으로 보관하는 아이템 한 종류의 수량이다.</summary>
[Serializable]
public struct ItemSaveData
{
    public const int RefinementStoneId = 1; // V4의 재련석 수량을 이어받는 고정 ID다.
    public int itemId; // 프로필과 기기 사이에서 동일한 아이템을 식별하는 값이다.
    public int count; // 보유 수량이 0인 항목은 저장하지 않는다.

    /// <summary>저장 목록에서 지정한 종류의 수량을 읽고 없는 항목은 0으로 처리한다.</summary>
    public static int GetCount(List<ItemSaveData> items, int itemId)
    {
        foreach (ItemSaveData item in items)
        {
            if (item.itemId == itemId)
            {
                return item.count;
            }
        }
        return 0;
    }
}

using BreakInfinity;

/// <summary>전투 씬의 관리자 없이 로비에서 선택한 저장본에 출석 또는 우편 보상을 반영한다.</summary>
internal static class RewardGiver
{
    /// <summary>등록된 아이템의 보유 한도와 즉시 지급할 골드의 합산 가능 여부를 확인한다.</summary>
    public static bool CanGrant(SaveData data, PlayerReward reward)
    {
        if (reward.Amount <= 0)
        {
            return false;
        }

        switch (reward.Type)
        {
            case PlayerRewardType.Item:
                return reward.Item != null && ItemCatalog.TryGetItem(reward.Item.ItemId, out ItemConfig item) &&
                    item == reward.Item && ItemSaveData.GetCount(data.itemDatas, item.ItemId) <= int.MaxValue - reward.Amount;
            case PlayerRewardType.Gold:
                BigDouble gold = data.Gold;
                BigDouble total = gold + reward.Amount;
                return total > gold && !BigDouble.IsInfinity(total);
            default:
                return false;
        }
    }

    /// <summary>수령 직전에 읽은 저장본의 인벤토리 또는 골드에 보상을 더한다.</summary>
    public static bool TryGrant(SaveData data, PlayerReward reward)
    {
        if (!CanGrant(data, reward))
        {
            return false;
        }

        switch (reward.Type)
        {
            case PlayerRewardType.Item:
                var inventory = new Inventory();
                inventory.RestoreItems(data.itemDatas);
                if (!inventory.TryStore(reward.Item.ItemId, reward.Amount))
                {
                    return false;
                }
                data.itemDatas = inventory.GetSaveData();
                return true;
            case PlayerRewardType.Gold:
                data.SetGold(data.Gold + reward.Amount);
                return true;
            default:
                return false;
        }
    }
}

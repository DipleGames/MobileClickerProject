using BreakInfinity;
using System;

/// <summary>전투 중 출석과 우편 보상을 조회하고 저장이 끝난 보상만 실제 보유량에 반영한다.</summary>
internal static class BattleRewardService
{
    /// <summary>보상 창에서 사용할 진행 번호와 수령 기록에 현재 인벤토리와 지갑 잔액을 연결한다.</summary>
    internal static SaveData GetProfile(SaveManager saves)
    {
        if (!saves.CanUseBattleRewards || !GameManager.Instance.IsGameInitialized)
        {
            return null;
        }

        var data = new SaveData();
        saves.CopyRewardRecords(data);
        data.itemDatas = GameManager.Instance.Inventory.GetSaveData();
        data.SetGold(GoldManager.Instance.CurrentGold, saves.LastStandardGold);
        return data;
    }

    /// <summary>수령 기록과 보상을 함께 저장하고 성공한 경우에만 전투의 인벤토리와 지갑을 갱신한다.</summary>
    internal static bool TryClaimReward(SaveManager saves, Func<SaveData, bool> applyReward, out SaveData saved)
    {
        saved = null;
        if (!saves.CanUseBattleRewards)
        {
            return false;
        }

        // 훈련 중 저장 잔액에는 바닥 골드가 포함되므로 실제 지갑에서 보상을 계산하고 미정산분은 저장본에만 더한다.
        BigDouble wallet = GoldManager.Instance.CurrentGold;
        BigDouble rewarded = wallet;
        if (!saves.TrySaveProgressChange(data =>
        {
            data.SetGold(wallet, saves.LastStandardGold);
            if (!applyReward(data))
            {
                return false;
            }
            rewarded = data.Gold;
            BattleProgressSnapshot.SetProgressGold(data, rewarded, saves.LastStandardGold);
            return true;
        }, out saved))
        {
            return false;
        }

        Inventory inventory = GameManager.Instance.Inventory;
        foreach (ItemSaveData item in saved.itemDatas)
        {
            if (inventory.GetCount(item.itemId) != item.count)
            {
                inventory.ApplySavedCount(saved.itemDatas, item.itemId);
            }
        }
        if (rewarded != wallet)
        {
            GoldManager.Instance.RestoreGold(rewarded);
        }
        return true;
    }
}

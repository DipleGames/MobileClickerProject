using System;
using System.IO;
using UnityEngine;

/// <summary>다이아 잔액은 서버에 두고 아이템과 교환 번호만 선택된 로비 저장본에 반영한다.</summary>
internal static class ShopDelivery
{
    /// <summary>세이브와 분리한 설치별 난수를 사용한다. 기기 백업과 함께 수령 권한이 복제되지 않게 한다.</summary>
    internal static string GetClaimId()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var directory = activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
        string root = directory.Call<string>("getAbsolutePath");
#else
        string root = Path.Combine(Application.persistentDataPath, "EditorDiamondShop");
        Directory.CreateDirectory(root);
#endif
        string path = Path.Combine(root, "shop-installation");
        if (!File.Exists(path))
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, Guid.NewGuid().ToString("N"));
            File.Move(temp, path);
        }
        return Guid.ParseExact(File.ReadAllText(path), "N").ToString("N");
    }

    /// <summary>기기에서는 계정 동기화가 가능한 상태에서만 아이템 수령을 시작한다.</summary>
    internal static bool CanSynchronize()
    {
#if UNITY_EDITOR
        return true;
#else
        CloudSaveService cloud = SaveManager.Instance.CloudSaveService;
        return cloud.IsCloudSaveEnabled && !cloud.RequiresLobby && !cloud.NeedsRefresh;
#endif
    }

    /// <summary>선택된 저장본에서 마지막 교환 번호를 읽고 읽기 실패와 첫 접속을 구분한다.</summary>
    internal static bool TryReadSequence(out long sequence)
    {
        bool loaded = SaveManager.Instance.LocalSaveService.TryLoad(out SaveData data);
        sequence = data?.lastShopDelivery ?? 0;
        return loaded;
    }

    /// <summary>아이템이 있는 현재 저장본을 SDK가 접수했는지 확인한다. 에디터 모의 지갑은 로컬만 사용한다.</summary>
    internal static bool IsRecorded(long sequence)
    {
        SaveManager saves = SaveManager.Instance;
        if (!saves.LocalSaveService.TryLoad(out SaveData data) || data == null || data.lastShopDelivery != sequence)
        {
            return false;
        }
#if UNITY_EDITOR
        return true;
#else
        CloudSaveService cloud = saves.CloudSaveService;
        return CanSynchronize() && !cloud.IsWriting &&
            cloud.BaseHistoryKey == SaveDataComparison.GetHistoryKey(data, SaveDataComparison.GetContentHash(data));
#endif
    }

    /// <summary>잔액과 현재 인벤토리의 남은 공간으로 구매 가능한 묶음 수를 구한다.</summary>
    internal static int GetMaxQuantity(ItemOffer offer, long balance)
    {
        if (offer.count <= 0 || offer.cost <= 0 || balance < offer.cost ||
            !SaveManager.Instance.LocalSaveService.TryLoad(out SaveData data))
        {
            return 0;
        }

        int owned = data == null ? 0 : ItemSaveData.GetCount(data.itemDatas, offer.itemId);
        int capacity = (int.MaxValue - owned) / offer.count;
        return (int)System.Math.Min(capacity, balance / offer.cost);
    }

    /// <summary>수령 권한을 요청한 시점과 같은 진행일 때만 아이템과 수령 번호를 함께 기록한다.</summary>
    internal static bool TryReceive(SaveManager saves, ItemDelivery delivery, long previous)
    {
        if (delivery == null || delivery.sequence <= 0 || delivery.count <= 0 ||
            !ItemCatalog.TryGetItem(delivery.itemId, out ItemConfig item) ||
            !saves.LocalSaveService.TryLoad(out SaveData current))
        {
            return false;
        }

        if (current != null && current.lastShopDelivery == delivery.sequence)
        {
            return true;
        }

        var reward = new PlayerReward(PlayerRewardType.Item, item, delivery.count);
        return saves.TrySaveLobbyReward(data =>
        {
            if (data.lastShopDelivery != previous || previous >= delivery.sequence || !RewardGiver.TryGrant(data, reward))
            {
                return false;
            }

            data.lastShopDelivery = delivery.sequence;
            return true;
        });
    }
}

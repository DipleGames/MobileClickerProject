#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

/// <summary>개발자 설정에서 편집한 정수와 재련석의 최종 보유량을 한 번의 진행 저장으로 확정한다.</summary>
public static class EditorItemCounts
{
    /// <summary>현재 전투 프로필에만 변경을 저장하고 성공한 수량과 재련석 선택 상태를 갱신한다.</summary>
    public static bool TrySave(GameManager game, IReadOnlyDictionary<int, int> counts)
    {
        if (game == null || !Application.IsPlaying(game.gameObject) || game != GameManager.Instance ||
            !game.IsGameInitialized || counts == null || counts.Count == 0)
        {
            return false;
        }

        SaveManager save = SaveManager.Instance;
        if (save == null || save.CloudSaveService.RequiresLobby)
        {
            return false;
        }

        ItemConfig essence = game.Awakening.Essence;
        bool changesStones = false;
        foreach (var entry in counts)
        {
            if (entry.Value < 0 || !ItemCatalog.TryGetItem(entry.Key, out ItemConfig item))
            {
                return false;
            }
            if (item != essence)
            {
                if (!RefinementManager.IsRefinementStone(item))
                {
                    return false;
                }
                changesStones = true;
            }
        }

        if (changesStones && RefinementManager.Instance == null)
        {
            return false;
        }
        if (!save.TrySaveProgressChange(data => TryApplyCounts(data, counts), out SaveData saved))
        {
            return false;
        }

        foreach (int itemId in counts.Keys)
        {
            game.Inventory.ApplySavedCount(saved.itemDatas, itemId);
        }
        if (changesStones)
        {
            RefinementManager.Instance.RefreshStonesForEditor();
        }
        return true;
    }

    /// <summary>저장 후보에서 입력한 수량만 변경하고 다른 아이템과 성장 진행도는 유지한다.</summary>
    private static bool TryApplyCounts(SaveData data, IReadOnlyDictionary<int, int> counts)
    {
        Inventory candidate = new();
        candidate.RestoreItems(data.itemDatas);
        bool changed = false;
        foreach (var entry in counts)
        {
            changed |= candidate.TrySetCountForEditor(entry.Key, entry.Value);
        }
        if (!changed)
        {
            return false;
        }
        data.itemDatas = candidate.GetSaveData();
        return true;
    }
}
#endif

using System;
using System.Collections.Generic;

public interface ISaveableStat
{
    int Level { get; }

    /// <summary>저장 알림 없이 강화 레벨을 복원한다.</summary>
    void SetLevel(int level);
}

/// <summary>게임 씬에 등록된 플레이어와 정령의 레벨을 계정별 저장본에 연결한다.</summary>
public sealed class StatManager : SingleTon<StatManager>
{
    private readonly Dictionary<int, ISaveableStat> _players = new(); // 플레이어의 활성 스탯이다.
    private readonly Dictionary<int, ISaveableStat> _spirits = new(); // 정령의 활성 스탯이다.
    private SaveData _loaded; // 미등록 ID와 구버전 0레벨을 보존할 원본이다.
    private bool _invalid; // 구성 오류가 있으면 불완전한 저장을 차단한다.

    public bool IsReady => !_invalid && _loaded != null;

    /// <summary>그룹별 ID를 등록하고 뒤늦게 활성화된 스탯도 복원한다.</summary>
    public void Register(UpgradeableConfig config, ISaveableStat stat)
    {
        bool spirit = config is SpiritStatConfig;
        var group = spirit ? _spirits : _players;
        if (config == null || (!spirit && !(config is PlayerStatConfig)) ||
            config.StatId <= 0 || !group.TryAdd(config.StatId, stat))
        {
            _invalid = true;
            throw new InvalidOperationException($"스탯 설정 누락 또는 잘못된 저장 ID: {config} ({stat})");
        }

        if (IsReady)
        {
            stat.SetLevel(StatSaveData.GetLevel(spirit ? _loaded.spiritStatDatas : _loaded.playerStatDatas, config.StatId));
        }
    }

    /// <summary>해제 전 마지막 레벨을 남겨 일시적으로 사라진 스탯도 보존한다.</summary>
    public void Unregister(UpgradeableConfig config, ISaveableStat stat)
    {
        if (config == null)
        {
            return;
        }
        bool spirit = config is SpiritStatConfig;
        var group = spirit ? _spirits : _players;
        if (group.TryGetValue(config.StatId, out var current) && ReferenceEquals(current, stat))
        {
            if (IsReady)
            {
                StoreLevel(spirit ? _loaded.spiritStatDatas : _loaded.playerStatDatas, config.StatId, stat.Level);
            }
            group.Remove(config.StatId);
        }
    }

    /// <summary>필수 스탯이 모두 등록된 뒤 저장 레벨을 적용한다.</summary>
    public void InitializeStats(SaveData data)
    {
        _loaded = null;
        if (_invalid || !HasRequiredStats(_players, SaveData.LegacyPlayerCount) ||
            !HasRequiredStats(_spirits, SaveData.LegacySpiritCount))
        {
            throw new InvalidOperationException("스탯 등록이 불완전하여 게임 초기화와 저장을 중단했습니다.");
        }
        foreach (var entry in _players)
        {
            entry.Value.SetLevel(StatSaveData.GetLevel(data.playerStatDatas, entry.Key));
        }
        foreach (var entry in _spirits)
        {
            entry.Value.SetLevel(StatSaveData.GetLevel(data.spiritStatDatas, entry.Key));
        }
        _loaded = data;
    }

    /// <summary>기존 게임 진행에 필요한 고정 ID가 빠지지 않았는지 확인한다.</summary>
    private static bool HasRequiredStats(Dictionary<int, ISaveableStat> group, int count)
    {
        for (int id = 1; id <= count; id++)
        {
            if (!group.ContainsKey(id))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>미등록 항목을 포함한 플레이어 스탯 저장 목록을 반환한다.</summary>
    public List<StatSaveData> GetPlayerStatSaveData()
    {
        return GetGroupSaveData(_players, _loaded.playerStatDatas);
    }

    /// <summary>미등록 항목을 포함한 정령 스탯 저장 목록을 반환한다.</summary>
    public List<StatSaveData> GetSpiritStatSaveData()
    {
        return GetGroupSaveData(_spirits, _loaded.spiritStatDatas);
    }

    /// <summary>원본을 복사한 뒤 현재 레벨을 반영하고 ID 순으로 정렬한다.</summary>
    private static List<StatSaveData> GetGroupSaveData(Dictionary<int, ISaveableStat> group, List<StatSaveData> source)
    {
        List<StatSaveData> target = new(Math.Max(source.Count, group.Count));
        foreach (var item in source)
        {
            target.Add(new StatSaveData(item.statId, item.level));
        }
        foreach (var entry in group)
        {
            StoreLevel(target, entry.Key, entry.Value.Level);
        }
        target.Sort((a, b) => a.statId.CompareTo(b.statId));
        return target;
    }

    /// <summary>실제 강화 전에는 기존 0과 신규 기본 레벨의 저장 표현을 유지한다.</summary>
    private static void StoreLevel(List<StatSaveData> target, int id, int level)
    {
        foreach (var item in target)
        {
            if (item.statId == id)
            {
                if (item.level != 0 || level != 1)
                {
                    item.level = level;
                }
                return;
            }
        }
        if (level != 1)
        {
            target.Add(new StatSaveData(id, level));
        }
    }
}

using System;
using System.Collections.Generic;

/// <summary>같은 저장 그룹에 속한 스탯의 ID와 원본 레벨을 관리한다.</summary>
[Serializable]
public abstract class StatGroup
{
    private readonly Dictionary<int, ISaveableStat> _stats = new(); // 그룹 안에서 저장 ID로 찾는 스탯이다.
    private List<StatSaveData> _source; // 미등록 ID와 구버전 0레벨을 보존할 원본이다.

    /// <summary>설정의 저장 ID를 등록하고 누락이나 중복으로 다른 레벨이 덮이는 것을 막는다.</summary>
    protected T Register<T>(T stat) where T : StatRuntime
    {
        int id = stat.Config.StatId;
        if (id <= 0 || !_stats.TryAdd(id, stat))
        {
            throw new InvalidOperationException($"{GetType().Name}의 저장 ID를 확인하세요. {stat.Config.name} ({id})");
        }
        return stat;
    }

    /// <summary>기존 버전에서 사용하던 필수 ID의 등록 여부를 확인한다.</summary>
    protected void RequireLegacyStats(int count)
    {
        for (int id = 1; id <= count; id++)
        {
            if (!_stats.ContainsKey(id))
            {
                throw new InvalidOperationException($"{GetType().Name}에 필수 저장 ID {id}가 없습니다.");
            }
        }
    }

    /// <summary>등록된 스탯의 레벨을 복원한다. 저장에 없는 신규 스탯은 1레벨로 시작한다.</summary>
    internal void RestoreLevels(List<StatSaveData> source)
    {
        _source = source;
        foreach (var entry in _stats)
        {
            entry.Value.SetLevel(StatSaveData.GetLevel(source, entry.Key));
        }
    }

    /// <summary>미등록 항목과 구버전 0레벨을 유지하면서 현재 레벨을 ID 순으로 복사한다.</summary>
    internal List<StatSaveData> GetSaveData()
    {
        List<StatSaveData> result = new(Math.Max(_source.Count, _stats.Count));
        foreach (var item in _source)
        {
            result.Add(new StatSaveData(item.statId, item.level));
        }

        foreach (var entry in _stats)
        {
            StoreLevel(result, entry.Key, entry.Value.Level);
        }

        result.Sort((a, b) => a.statId.CompareTo(b.statId));
        return result;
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

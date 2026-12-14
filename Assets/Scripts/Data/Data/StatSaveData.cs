using System;
using System.Collections.Generic;

[Serializable]
public sealed class StatSaveData
{
    public int statId; // 그룹 안에서 출시 후 변경하거나 재사용하지 않는 ID다.
    public int level; // 구버전의 0도 원래 해시를 유지하도록 보존한다.

    /// <summary>스탯 ID와 저장 레벨을 묶는다.</summary>
    public StatSaveData(int statId, int level)
    {
        this.statId = statId;
        this.level = level;
    }

    /// <summary>기존 스탯을 고정 ID 순으로 1레벨에 배치한다.</summary>
    public static List<StatSaveData> CreateDefaults(int count)
    {
        List<StatSaveData> stats = new(count);
        for (int id = 1; id <= count; id++)
        {
            stats.Add(new StatSaveData(id, 1));
        }
        return stats;
    }

    /// <summary>저장되지 않은 신규 스탯은 1레벨로 취급한다.</summary>
    public static int GetLevel(List<StatSaveData> stats, int id)
    {
        foreach (StatSaveData stat in stats)
        {
            if (stat.statId == id)
            {
                return stat.level;
            }
        }
        return 1;
    }
}

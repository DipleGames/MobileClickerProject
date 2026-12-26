using System;
using System.Collections.Generic;

/// <summary>선택한 프로필의 마지막 확정 기록을 기준으로 던전별 잔여 횟수와 다음 저장 후보를 계산한다.</summary>
public sealed class DungeonEntryLedger
{
    private readonly List<DungeonEntryData> _entries = new(); // 설정 목록에서 빠진 던전도 마지막 입장 기록을 보존한다.
    private int _latestDay; // 출석 또는 입장으로 확정된 가장 최근 한국 날짜다.

    /// <summary>프로필을 바꾸면 이전 계정의 기록을 비우고, 저장 확정 시에는 해당 저장본으로 교체한다.</summary>
    internal void RestoreEntries(SaveData data)
    {
        _entries.Clear();
        _latestDay = data?.lastAttendanceDay ?? 0;
        if (data == null)
        {
            return;
        }

        foreach (DungeonEntryData entry in data.dungeonEntries)
        {
            _entries.Add(entry);
            _latestDay = Math.Max(_latestDay, entry.lastEntryDay);
        }
    }

    /// <summary>일반 진행 저장과 같은 프로필의 진행 초기화에 사용할 독립적인 복사본을 만든다.</summary>
    internal List<DungeonEntryData> CopyEntries()
    {
        return new List<DungeonEntryData>(_entries);
    }

    /// <summary>확인한 날짜가 마지막 입장 또는 출석일보다 이전이면 다른 던전에서도 입장을 막는다.</summary>
    public bool IsClockReversed(KoreaCalendar now)
    {
        return now.Day > 0 && now.Day < _latestDay;
    }

    /// <summary>첫 날짜 확인 전에는 입장을 보류하고 확인 후에는 해당 일일·주간 사용량만 반영한다.</summary>
    public int GetRemainingEntries(DungeonConfig dungeon, KoreaCalendar now)
    {
        if (now.Day == 0 || dungeon == null || dungeon.DungeonId <= 0 || dungeon.EntryLimit <= 0 || IsClockReversed(now) ||
            (dungeon.Period != DungeonPeriod.Daily && dungeon.Period != DungeonPeriod.Weekly))
        {
            return 0;
        }

        int startDay = dungeon.Period == DungeonPeriod.Weekly ? now.Day - now.Day % KoreaCalendar.DaysPerWeek : now.Day;
        foreach (DungeonEntryData entry in _entries)
        {
            if (entry.dungeonId == dungeon.DungeonId && entry.lastEntryDay >= startDay)
            {
                return Math.Max(0, dungeon.EntryLimit - entry.usedEntries);
            }
        }
        return dungeon.EntryLimit;
    }

    /// <summary>도전 종료 시 입장한 날짜의 사용량을 저장 후보에만 반영하고 확정 전에는 원본을 유지한다.</summary>
    internal bool TryApplyEntry(DungeonConfig dungeon, KoreaCalendar enteredAt, List<DungeonEntryData> updated)
    {
        int remaining = GetRemainingEntries(dungeon, enteredAt);
        if (remaining <= 0)
        {
            return false;
        }

        DungeonEntryData next = new()
        {
            dungeonId = dungeon.DungeonId,
            lastEntryDay = enteredAt.Day,
            usedEntries = dungeon.EntryLimit - remaining + 1
        };
        for (int i = 0; i < updated.Count; i++)
        {
            if (updated[i].dungeonId == dungeon.DungeonId)
            {
                updated[i] = next;
                return true;
            }
        }
        updated.Add(next);
        return true;
    }
}

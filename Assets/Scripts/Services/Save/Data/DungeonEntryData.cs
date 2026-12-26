using System;

/// <summary>프로필에서 한 던전의 마지막 입장일과 해당 주기의 누적 사용량을 보존한다.</summary>
[Serializable]
public struct DungeonEntryData
{
    public int dungeonId; // 이름이나 목록 순서가 바뀌어도 유지할 던전 고유 번호다.
    public int lastEntryDay; // 마지막으로 입장한 한국 날짜를 서기 1년부터 지난 일수로 기록한다.
    public int usedEntries; // 마지막 입장일이 속한 주기에 사용한 횟수다.
}

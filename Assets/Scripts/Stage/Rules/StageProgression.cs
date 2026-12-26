/// <summary>계층 입구는 현재 계층의 마지막 스테이지이며, 승리한 다음 스테이지부터 새 계층이다.</summary>
public static class StageProgression
{
    public const int StagesPerLayer = 50; // 계층 입구를 포함한 한 계층의 스테이지 수
    public const int StagesPerGroup = 5; // 마지막에 지역 보스가 등장하고 패배 시 처음으로 돌아가는 묶음이다.

    /// <summary>현재 단계가 속한 지역 보스 구간의 첫 스테이지를 구한다.</summary>
    public static int GetGroupStart(int stage)
    {
        return stage - (stage - 1) % StagesPerGroup;
    }

    /// <summary>계층 보스 도전을 제공할 수 있는 마지막 스테이지인지 판단한다.</summary>
    public static bool IsLayerEntrance(int stage)
    {
        return stage > 0 && stage % StagesPerLayer == 0;
    }

    /// <summary>현재 스테이지에 도착하기 전에 돌파한 계층 수를 반환한다.</summary>
    public static int GetClearedLayerCount(int stage)
    {
        return (stage - 1) / StagesPerLayer;
    }
}

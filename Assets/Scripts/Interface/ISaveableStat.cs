public interface ISaveableStat
{
    int Level { get; }

    /// <summary>저장 요청을 발생시키지 않고 레벨을 복원한다.</summary>
    void SetLevel(int level);
}

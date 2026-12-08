using System;

/// <summary>
/// 저장이 필요한 게임 진행 변경을 저장 담당자에게 알린다.
/// </summary>
public static class SaveDataChanges
{
    public static event Action Changed;

    /// <summary>
    /// 비용 차감과 진행 변경이 완료된 뒤 저장 요청을 전달한다.
    /// </summary>
    public static void Notify()
    {
        SaveDiagnostics.Count(SaveDiagnostics.Metric.Notify);
        Changed?.Invoke();
    }
}

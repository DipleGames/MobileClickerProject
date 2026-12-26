using UnityEngine;

/// <summary>전투 중 놓은 리소스는 전환 시점까지 모으고, 교체가 누적되거나 메모리가 부족하면 먼저 회수한다.</summary>
internal sealed class CombatAssetCleanup
{
    private const int MaxPendingChanges = 5; // 전환이 없을 때 회수를 예약할 무기·정령 교체 횟수다.
    private const float FallbackDelay = 1f; // 전투 대상 교체와 프레임 끝 저장에서 회수 시점을 떨어뜨린다.
    private int _changes; // 마지막 회수 시작 이후 놓은 리소스 묶음 수다.
    private float _fallbackAt; // 한도에 도달한 뒤 다음 일반 전투에서 회수할 수 있는 시각이다.
    private bool _urgent; // 기기 경고는 대기 중인 교체가 없어도 처리한다.
    private AsyncOperation _operation; // 진행 중인 전역 회수와 새 요청을 구분한다.

    public bool HasPending => _changes > 0 || _urgent;
    public bool IsRunning => _operation != null && !_operation.isDone;

    /// <summary>교체 사실만 기록하고 한도 도달 이후의 추가 요청으로 대기 시간이 연장되지 않게 한다.</summary>
    public void Request()
    {
        _changes++;
        if (_changes == MaxPendingChanges)
        {
            _fallbackAt = Time.unscaledTime + FallbackDelay;
        }
    }

    /// <summary>기기 경고에 즉시 대응하고 이미 회수 중이면 그사이 새로 놓은 리소스만 다음 회수로 넘긴다.</summary>
    public void HandleLowMemory()
    {
        if (!IsRunning || _changes > 0)
        {
            _urgent = true;
            ReleasePending();
        }
    }

    /// <summary>계층 입구를 우선하고 일반 전투에서는 교체가 누적된 경우에만 회수한다.</summary>
    public void UpdatePending(bool atGate, bool inRegularBattle)
    {
        if (_urgent || atGate || (inRegularBattle && _changes >= MaxPendingChanges && Time.unscaledTime >= _fallbackAt))
        {
            ReleasePending();
        }
    }

    /// <summary>회수가 끝날 때까지 중복 실행을 막고 진행 중 새로 들어오는 요청은 보존한다.</summary>
    public void ReleasePending()
    {
        if (!HasPending || IsRunning)
        {
            return;
        }
        _changes = 0;
        _urgent = false;
        _operation = Resources.UnloadUnusedAssets();
    }
}

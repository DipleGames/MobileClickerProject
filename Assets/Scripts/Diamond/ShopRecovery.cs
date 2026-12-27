using System;

/// <summary>다른 설치에서 이미 쓰기 권한을 받은 교환이다.</summary>
internal sealed class DeliveryClaimedException : Exception
{
}

internal enum DeliveryStep
{
    Ready,
    Claim,
    Confirm,
    WaitForSync
}

/// <summary>저장본과 지갑이 일치할 때만 수령을 진행하고 통신 실패 시 재조회 횟수를 제한한다.</summary>
internal sealed class ShopRecovery
{
    private int _attempt; // 연속 실패 시 예약한 재조회 횟수다.
    private double _retryAt = double.PositiveInfinity; // 로비를 유지하는 동안 다음 재조회 시각이다.

    /// <summary>현재 저장본의 기록만으로 확인할 수 없는 수령은 동기화를 기다린다.</summary>
    internal static DeliveryStep GetStep(long local, long completed, long pending, long revision)
    {
        if (local < 0 || local > revision || completed < 0 || completed > revision ||
            (pending != 0 && (pending <= completed || pending > revision)))
        {
            return DeliveryStep.WaitForSync;
        }
        if (pending != 0 && local == pending)
        {
            return DeliveryStep.Confirm;
        }
        if ((completed != 0 && local != completed) || (pending != 0 && local > pending))
        {
            return DeliveryStep.WaitForSync;
        }
        return pending == 0 ? DeliveryStep.Ready : DeliveryStep.Claim;
    }

    /// <summary>여러 실패가 겹쳐도 2초, 5초, 15초 간격으로 한 번씩만 예약한다.</summary>
    internal bool Schedule(double now)
    {
        if (!double.IsPositiveInfinity(_retryAt))
        {
            return true;
        }
        if (_attempt >= 3)
        {
            return false;
        }
        _retryAt = now + (_attempt == 0 ? 2 : _attempt == 1 ? 5 : 15);
        _attempt++;
        return true;
    }

    /// <summary>진행 중인 요청이 끝난 뒤 만료된 예약만 꺼낸다.</summary>
    internal bool TryBegin(double now)
    {
        if (now < _retryAt)
        {
            return false;
        }
        _retryAt = double.PositiveInfinity;
        return true;
    }

    /// <summary>직접 새로고침하거나 복구가 끝나면 이전 예약과 횟수를 지운다.</summary>
    internal void Reset()
    {
        _attempt = 0;
        _retryAt = double.PositiveInfinity;
    }
}

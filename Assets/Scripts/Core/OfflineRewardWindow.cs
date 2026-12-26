using System;

/// <summary>서버 시각 확인 전에 시작한 전투에서는 이전 복귀 기준을 유지하고 접속해 있던 시간만 제외한다.</summary>
internal sealed class OfflineRewardWindow
{
    private double _connectedAt; // 로비 대기를 포함해 이번 접속에서 제외할 구간의 시작 초다.
    private double? _pausedAt; // 백그라운드에 머문 시간은 플레이 시간에서 제외한다.
    private long _startTicks; // 저장할 때마다 같은 원본에서 계산해 중복 차감을 막는다.

    /// <summary>로비 진입이나 직접 실행 시 새 접속 구간을 시작한다.</summary>
    internal void BeginSession(double realtime)
    {
        _connectedAt = realtime;
        _pausedAt = null;
        _startTicks = 0;
    }

    /// <summary>미정산 상태로 입장한 경우에만 선택한 프로필의 이전 기준을 보존한다.</summary>
    internal void BeginCombat(SaveData data, bool synchronized)
    {
        if (synchronized)
        {
            _startTicks = 0;
            return;
        }
        _startTicks = data.GetHighestReachedStage() >= 2 ? data.GetRewardStartTicks() : SaveData.NoRewardBaseline;
    }

    /// <summary>앱이 백그라운드에 있었던 구간은 복귀 보상 대상 시간으로 남긴다.</summary>
    internal void SetPaused(bool paused, double realtime)
    {
        if (paused)
        {
            _pausedAt ??= realtime;
        }
        else if (_pausedAt.HasValue)
        {
            _connectedAt += realtime - _pausedAt.Value;
            _pausedAt = null;
        }
    }

    /// <summary>미지급 기준에 이번 접속 시간만 더한다. 첫 기준이 없던 계정은 동기화 후 현재 저장부터 시간을 센다.</summary>
    internal long GetDeferredStartTicks(double realtime, bool synchronized)
    {
        if (_startTicks <= 0)
        {
            return synchronized ? 0 : _startTicks;
        }

        double activeSeconds = Math.Max(0d, (_pausedAt ?? realtime) - _connectedAt);
        return Math.Min(DateTime.MaxValue.Ticks, _startTicks + TimeSpan.FromSeconds(activeSeconds).Ticks);
    }
}

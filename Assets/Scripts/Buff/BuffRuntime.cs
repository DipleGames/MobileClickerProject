using System;

public class BuffRuntime
{
    public BuffConfig Config { get; }
    private long _savedExpiration; // 재실행한 경우에는 저장본의 UTC 만료 시각을 사용한다.
    private double? _expiresAtRealtime; // 이번 실행에서 받은 축복은 동기화가 늦어져도 원래 지속시간을 보장한다.

    public long ExpiresAtUtcTicks => _expiresAtRealtime.HasValue
        ? GameTimeService.GetUtcAt(_expiresAtRealtime.Value).UtcDateTime.Ticks : _savedExpiration;
    public float RemainingSeconds => _expiresAtRealtime.HasValue
        ? (float)Math.Max(0d, _expiresAtRealtime.Value - GameTimeService.Realtime)
        : GetRemainingSeconds(_savedExpiration, Config.durationSeconds);
    public bool IsActive => RemainingSeconds > 0f;

    /// <summary>
    /// 설정과 복원한 UTC 만료 시각을 연결한다.
    /// </summary>
    public BuffRuntime(BuffConfig config, long expiresAtUtcTicks = 0)
    {
        Config = config;
        _savedExpiration = expiresAtUtcTicks;
    }

    /// <summary>로비와 전투에서 같은 시각으로 저장된 축복을 계산하고 원래 지속시간까지만 표시한다.</summary>
    internal static float GetRemainingSeconds(long expiration, float duration)
    {
        if (expiration == 0)
        {
            return 0f;
        }
        double seconds = (expiration - GameTimeService.UtcNow.UtcDateTime.Ticks) / (double)TimeSpan.TicksPerSecond;
        return (float)Math.Clamp(seconds, 0d, duration);
    }

    /// <summary>
    /// 기기 시각 변경과 무관하게 실행 중 경과 시간으로 축복의 종료 시점을 정한다.
    /// </summary>
    public void Activate()
    {
        _expiresAtRealtime = GameTimeService.Realtime + Config.durationSeconds;
    }

    /// <summary>
    /// 저장된 시각과 실행 중 만료 시점을 모두 비워 종료를 한 번만 처리한다.
    /// </summary>
    public void ClearExpiration()
    {
        _expiresAtRealtime = null;
        _savedExpiration = 0;
    }

    /// <summary>
    /// 런타임과 분리된 저장 데이터를 반환한다.
    /// </summary>
    public BuffData GetSaveData()
    {
        return new BuffData { buffType = Config.buffType, expiresAtUtcTicks = ExpiresAtUtcTicks };
    }
}

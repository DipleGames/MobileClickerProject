using System;

public class BuffRuntime
{
    public BuffConfig Config { get; }
    public long ExpiresAtUtcTicks { get; private set; }
    public float RemainingSeconds => (float)Math.Max(0d, (ExpiresAtUtcTicks - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond);
    public bool IsActive => RemainingSeconds > 0f;

    /// <summary>
    /// 설정과 저장된 만료 시각을 연결한다.
    /// </summary>
    public BuffRuntime(BuffConfig config, long expiresAtUtcTicks = 0)
    {
        Config = config;
        ExpiresAtUtcTicks = expiresAtUtcTicks;
    }

    /// <summary>
    /// 현재 시각부터 설정된 지속시간 동안 활성화한다.
    /// </summary>
    public void Activate()
    {
        ExpiresAtUtcTicks = DateTime.UtcNow.AddSeconds(Config.durationSeconds).Ticks;
    }

    /// <summary>
    /// 만료 시각을 비워 종료를 한 번만 처리한다.
    /// </summary>
    public void ClearExpiration()
    {
        ExpiresAtUtcTicks = 0;
    }

    /// <summary>
    /// 런타임과 분리된 저장 데이터를 반환한다.
    /// </summary>
    public BuffData GetSaveData()
    {
        return new BuffData { buffType = Config.buffType, expiresAtUtcTicks = ExpiresAtUtcTicks };
    }
}

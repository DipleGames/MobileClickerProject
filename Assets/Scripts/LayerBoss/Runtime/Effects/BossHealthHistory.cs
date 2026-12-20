using BreakInfinity;
using System;

/// <summary>시간 회귀가 참조하는 직전 10초의 체력만 0.1초 간격으로 보관한다.</summary>
public sealed class BossHealthHistory
{
    private const int SamplesPerSecond = 10; // 보스 시간 1초에 보관할 체력 수
    private readonly BigDouble[] _samples = new BigDouble[10 * SamplesPerSecond + 1]; // 현재 시점과 과거 10초의 체력
    private int _latest; // 마지막으로 기록한 보스 시간의 표본 번호

    /// <summary>전투 시간이 짧으면 진입 당시 체력을 참조한다.</summary>
    public BossHealthHistory(BigDouble initialHealth)
    {
        _samples[0] = initialHealth;
    }

    /// <summary>빙결을 제외한 시각이 다음 기록 간격에 도달했을 때만 표본을 추가한다.</summary>
    public void Record(float elapsed, BigDouble health)
    {
        int sample = (int)(elapsed * SamplesPerSecond);
        while (_latest < sample)
        {
            _latest++;
            _samples[_latest % _samples.Length] = health;
        }
    }

    /// <summary>전투 시작 이전으로 넘어가지 않는 범위에서 과거의 체력을 반환한다.</summary>
    public BigDouble GetPastHealth(float seconds)
    {
        int offset = Math.Clamp((int)Math.Round(seconds * SamplesPerSecond), 1, _samples.Length - 1);
        return _samples[Math.Max(0, _latest - offset) % _samples.Length];
    }
}

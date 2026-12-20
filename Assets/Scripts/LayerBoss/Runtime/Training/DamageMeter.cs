using System;
using System.Collections.Generic;

/// <summary>첫 적중부터 누적한 피해와 최근 5초간의 피해를 따로 집계한다.</summary>
public sealed class DamageMeter
{
    private const double Window = 5d; // 현재 DPS에 포함할 전투 시간
    private readonly Queue<(double time, double damage)> _hits = new(); // 최근 구간에 들어온 유효 피해
    private double _startedAt; // 첫 타격이 들어온 시각

    public double Total { get; private set; } // 측정 초기화 이후의 누적 피해

    /// <summary>정상적인 피해만 기록하고 지난 구간의 타격은 버린다.</summary>
    public void Record(double damage, double now)
    {
        if (damage <= 0d || double.IsNaN(damage) || double.IsInfinity(damage))
        {
            return;
        }

        if (Total == 0d)
        {
            _startedAt = now;
        }
        Total = Math.Min(double.MaxValue, Total + damage);
        RemoveExpiredHits(now);
        _hits.Enqueue((now, damage));
    }

    /// <summary>첫 1초의 급격한 변동을 줄이고 타격이 끊겨도 최근 DPS가 0으로 내려가게 한다.</summary>
    public (double current, double average) GetDps(double now)
    {
        RemoveExpiredHits(now);
        double recent = 0d;
        foreach (var hit in _hits)
        {
            recent += hit.damage;
        }

        double elapsed = Math.Max(1d, now - _startedAt);
        return (Math.Min(double.MaxValue, recent) / Math.Min(Window, elapsed), Total / elapsed);
    }

    /// <summary>새 측정의 시작 시각은 다음 유효 타격으로 정한다.</summary>
    public void Reset()
    {
        _hits.Clear();
        Total = 0d;
    }

    /// <summary>현재 측정 구간보다 오래된 타격을 시간순으로 제거한다.</summary>
    private void RemoveExpiredHits(double now)
    {
        while (_hits.Count > 0 && _hits.Peek().time <= now - Window)
        {
            _hits.Dequeue();
        }
    }
}

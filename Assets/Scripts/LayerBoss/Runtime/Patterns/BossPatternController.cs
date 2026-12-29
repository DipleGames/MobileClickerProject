using System.Collections.Generic;
using UnityEngine;

public enum BossGesture
{
    Idle,
    Raise,
    Guard,
    Burst
}

/// <summary>한 도전에서 한 동작씩 시전한다. 체력 구간을 먼저 소진하고 밀린 공용 패턴은 한 번만 쓴다.</summary>
public sealed class BossPatternController
{
    private readonly List<BossPattern> _common = new(); // 종류별 중복을 제외한 일반·대응 패턴
    private BossPattern _lastCommon; // 직전 공용 패턴은 고유 패턴을 거쳐도 기억한다.
    private BossPattern _pending; // 시전 준비 시간이 다를 때 사용할 후보
    private float _longestWindup; // 적중 목표에서 가장 일찍 예고할 수 있는 시간
    private float _nextCast; // 대응 완료 후 다음 공용 예고가 가능한 시각
    private readonly List<HealthPattern> _thresholds = new(); // 남은 체력이 높은 순서의 강화 동작
    private readonly float _interval; // 공용 패턴의 적중 간격
    private int _nextThreshold; // 한 번 사용한 구간은 회복해도 되돌리지 않는다.
    private double _lowestHealth = 1d; // 시전 도중 지나친 체력 구간을 기억하는 최저 비율
    private float _nextImpact; // 공용 패턴의 다음 목표 적중 시각
    private float _castStart; // 현재 동작을 시작한 보스 시간

    public BossPattern Current { get; private set; } // 시전 중인 패턴, 대기 중에는 비어 있다.
    public BossGesture Gesture { get; private set; } // 초상에 전달할 동작
    public float Pose { get; private set; } // 대기 자세에서 동작 정점까지의 진행도
    public bool HasHit { get; private set; } // 연출이 정점을 통과했는지 여부

    /// <summary>모션 보간과 별개로 실제 발동까지 채워진 시간 비율을 구한다.</summary>
    public float GetCastProgress(float elapsed)
    {
        return Current == null ? 0f : Mathf.Clamp01((elapsed - _castStart) / Current.windup);
    }

    /// <summary>설정 에셋을 수정하지 않고 이번 도전에서 사용할 패턴과 순서를 정한다.</summary>
    public BossPatternController(LayerBossChallenge challenge)
    {
        foreach (HealthPattern entry in challenge.HealthPatterns ?? System.Array.Empty<HealthPattern>())
        {
            if (entry?.IsReady == true)
            {
                _thresholds.Add(entry);
            }
        }
        _thresholds.Sort((a, b) => b.healthPercent.CompareTo(a.healthPercent));

        CommonPatternSet common = challenge.CommonPatterns;
        if (common == null)
        {
            return;
        }

        var kinds = new HashSet<DebuffKind>();
        foreach (DebuffPattern pattern in common.patterns ?? System.Array.Empty<DebuffPattern>())
        {
            if (pattern != null && pattern.IsReady && pattern.duration > 0f
                && pattern.kind != DebuffKind.SpiritChain && kinds.Add(pattern.kind))
            {
                _common.Add(pattern);
            }
        }
        var counters = new HashSet<CounterKind>();
        foreach (CounterPattern pattern in common.counters ?? System.Array.Empty<CounterPattern>())
        {
            if (pattern != null && pattern.IsConfigured && counters.Add(pattern.kind))
            {
                _common.Add(pattern);
            }
        }
        foreach (BossPattern pattern in _common)
        {
            _longestWindup = Mathf.Max(_longestWindup, pattern.windup);
        }
        _interval = Mathf.Max(0.1f, challenge.CommonInterval);
        _nextImpact = common.firstImpact;
    }

    /// <summary>한 번에 여러 구간을 통과하거나 시전 대기 중 체력이 회복돼도 경계를 보존한다.</summary>
    public void RecordHealth(double ratio)
    {
        _lowestHealth = System.Math.Min(_lowestHealth, ratio);
    }

    /// <summary>현재 자세를 갱신하고 이번 프레임에 한 번 적용할 효과만 반환한다.</summary>
    public BossPattern Tick(float elapsed, BossCounterController counters)
    {
        if (Current == null)
        {
            return TryStartCast(elapsed, counters);
        }

        float sinceImpact = elapsed - _castStart - Current.windup;
        if (sinceImpact < 0f)
        {
            Pose = Mathf.SmoothStep(0f, 1f, (elapsed - _castStart) / Current.windup);
            return null;
        }

        if (!HasHit)
        {
            HasHit = true;
            Pose = 1f;
            if (Current is DebuffPattern)
            {
                _nextImpact = elapsed + _interval;
            }
            return Current is BuffPattern { applyOnCast: true } ? null : Current;
        }

        if (Current is CounterPattern && counters.Active)
        {
            Pose = Mathf.SmoothStep(1f, 0f, sinceImpact / Current.recovery);
            return null;
        }
        if (sinceImpact < Current.recovery)
        {
            Pose = Mathf.SmoothStep(1f, 0f, sinceImpact / Current.recovery);
            return null;
        }

        if (Current is CounterPattern)
        {
            // 대응 종료 뒤에는 예고 시간까지 앞당겨 차감하지 않는다.
            _nextCast = elapsed + _interval;
            _nextImpact = 0f;
        }
        Current = null;
        Gesture = BossGesture.Idle;
        Pose = 0f;
        HasHit = false;
        return TryStartCast(elapsed, counters);
    }

    /// <summary>대기 중인 강화가 없을 때만 일반 또는 대응 패턴을 예고한다.</summary>
    private BossPattern TryStartCast(float elapsed, BossCounterController counters)
    {
        if (_nextThreshold < _thresholds.Count)
        {
            HealthPattern entry = _thresholds[_nextThreshold];
            if (_lowestHealth <= entry.healthPercent / 100d)
            {
                _nextThreshold++;
                _castStart = elapsed;
                Current = entry.buff;
                Gesture = entry.motion == BuffMotion.Guard ? BossGesture.Guard : BossGesture.Burst;
                return entry.buff.applyOnCast ? entry.buff : null;
            }
        }

        if (elapsed < _nextCast || elapsed < _nextImpact - _longestWindup)
        {
            return null;
        }
        if (_pending == null || !CanSelect(_pending, counters))
        {
            _pending = SelectCommon(counters);
        }
        if (_pending != null && elapsed >= _nextImpact - _pending.windup)
        {
            _castStart = elapsed;
            Current = _lastCommon = _pending;
            _pending = null;
            Gesture = BossGesture.Raise;
        }
        return null;
    }

    /// <summary>직전 일반 패턴과 연속 대응을 제외하고, 실제 시전 시점의 입력 가능 여부를 확인한다.</summary>
    private bool CanSelect(BossPattern pattern, BossCounterController counters)
    {
        if (pattern == _lastCommon)
        {
            return false;
        }
        return pattern is not CounterPattern counter || (_lastCommon is not CounterPattern && counters.CanBegin(counter));
    }

    /// <summary>종류별 가중치 없이 이번에 발동 가능한 전체 후보를 균등하게 추첨한다.</summary>
    private BossPattern SelectCommon(BossCounterController counters)
    {
        BossPattern selected = null;
        int count = 0;
        foreach (BossPattern pattern in _common)
        {
            if (CanSelect(pattern, counters) && Random.Range(0, ++count) == 0)
            {
                selected = pattern;
            }
        }
        return selected;
    }
}

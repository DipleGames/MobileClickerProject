using System.Collections.Generic;
using UnityEngine;

public enum BossGesture
{
    Idle,
    Raise,
    Guard,
    Burst
}

/// <summary>한 도전에서 한 동작씩 시전한다. 체력 구간을 먼저 소진하고 밀린 디버프는 한 번만 쓴다.</summary>
public sealed class BossPatternController
{
    private readonly List<DebuffPattern> _debuffs = new(); // 중복을 제외한 공용 디버프
    private readonly List<HealthPattern> _thresholds = new(); // 남은 체력이 높은 순서의 강화 동작
    private readonly float _interval; // 공용 패턴의 적중 간격
    private int _nextThreshold; // 한 번 사용한 구간은 회복해도 되돌리지 않는다.
    private double _lowestHealth = 1d; // 시전 도중 지나친 체력 구간을 기억하는 최저 비율
    private int _nextDebuff; // 예고 시간을 계산할 다음 디버프
    private float _nextImpact; // 공용 패턴의 다음 목표 적중 시각
    private float _castStart; // 현재 동작을 시작한 보스 시간

    public BossPattern Current { get; private set; } // 시전 중인 패턴, 대기 중에는 비어 있다.
    public BossGesture Gesture { get; private set; } // 초상에 전달할 동작
    public float Pose { get; private set; } // 대기 자세에서 동작 정점까지의 진행도
    public bool HasHit { get; private set; } // 연출이 정점을 통과했는지 여부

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
        if (common == null || common.patterns == null)
        {
            return;
        }

        var kinds = new HashSet<DebuffKind>();
        foreach (DebuffPattern pattern in common.patterns)
        {
            if (pattern != null && pattern.IsReady && pattern.duration > 0f && kinds.Add(pattern.kind))
            {
                _debuffs.Add(pattern);
            }
        }
        _interval = Mathf.Max(0.1f, challenge.CommonInterval);
        _nextImpact = common.firstImpact;
        if (_debuffs.Count > 1)
        {
            _nextDebuff = Random.Range(0, _debuffs.Count);
        }
    }

    /// <summary>한 번에 여러 구간을 통과하거나 시전 대기 중 체력이 회복돼도 경계를 보존한다.</summary>
    public void RecordHealth(double ratio)
    {
        _lowestHealth = System.Math.Min(_lowestHealth, ratio);
    }

    /// <summary>현재 자세를 갱신하고 이번 프레임에 한 번 적용할 효과만 반환한다.</summary>
    public BossPattern Tick(float elapsed)
    {
        if (Current == null)
        {
            return TryStartCast(elapsed);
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
                ScheduleNextDebuff(elapsed);
            }
            return Current is BuffPattern { applyOnCast: true } ? null : Current;
        }

        if (sinceImpact < Current.recovery)
        {
            Pose = Mathf.SmoothStep(1f, 0f, sinceImpact / Current.recovery);
            return null;
        }

        Current = null;
        Gesture = BossGesture.Idle;
        Pose = 0f;
        HasHit = false;
        return TryStartCast(elapsed);
    }

    /// <summary>대기 중인 강화가 없을 때만 공용 디버프를 예고한다.</summary>
    private BossPattern TryStartCast(float elapsed)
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

        if (_debuffs.Count > 0 && elapsed >= _nextImpact - _debuffs[_nextDebuff].windup)
        {
            _castStart = elapsed;
            Current = _debuffs[_nextDebuff];
            Gesture = BossGesture.Raise;
        }
        return null;
    }

    /// <summary>실제 적중 시각부터 다시 세고 직전에 사용한 항목을 제외한 구간에서 한 번만 뽑는다.</summary>
    private void ScheduleNextDebuff(float elapsed)
    {
        _nextImpact = elapsed + _interval;
        if (_debuffs.Count > 1)
        {
            int offset = Random.Range(1, _debuffs.Count);
            _nextDebuff = (_nextDebuff + offset) % _debuffs.Count;
        }
    }
}

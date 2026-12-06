using System;
using System.Diagnostics;
using UnityEngine.Profiling;

/// <summary>
/// 개발 빌드에서만 저장 횟수, 실행 시간과 판단 근거를 기록한다.
/// </summary>
public static class SaveDiagnostics
{
    public enum Metric
    {
        Notify, LocalRequest, LocalWrite, CloudRequest, CloudWrite, Merged,
        CloudSuccess, CloudFailure, Timeout, Serialize, Hash, FileWrite, Open, Read, Commit
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private static readonly long[] _counts = new long[16]; // 항목별 누적 실행 횟수다.
    private static readonly double[] _milliseconds = new double[16]; // 항목별 누적 소요 시간이다.
    private static readonly string[] _names = Enum.GetNames(typeof(Metric)); // Profiler 샘플 이름을 재사용한다.
#endif

    /// <summary>개발 빌드에서 동기 CPU 구간의 측정을 시작한다.</summary>
    public static long BeginSample(Metric metric)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Profiler.BeginSample(_names[(int)metric]);
        return Stopwatch.GetTimestamp();
#else
        return 0;
#endif
    }

    /// <summary>개발 빌드에서 동기 CPU 구간의 측정을 끝낸다.</summary>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void EndSample(Metric metric, long started)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        RecordElapsed(metric, started);
        Profiler.EndSample();
#endif
    }

    /// <summary>비동기 API의 응답 시간을 측정할 시작 시각을 반환한다.</summary>
    public static long GetTimestamp()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return Stopwatch.GetTimestamp();
#else
        return 0;
#endif
    }

    /// <summary>비동기 대기 시간을 CPU 샘플과 분리해 누적한다.</summary>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void RecordElapsed(Metric metric, long started)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        _counts[(int)metric]++;
        _milliseconds[(int)metric] += (Stopwatch.GetTimestamp() - started) * 1000d / Stopwatch.Frequency;
#endif
    }

    /// <summary>개발용 요청 또는 결과 횟수를 증가시킨다.</summary>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Count(Metric metric)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        _counts[(int)metric]++;
#endif
    }

    /// <summary>릴리스에서 인수 문자열 생성까지 생략하는 진단 로그를 출력한다.</summary>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Log(string message)
    {
        UnityEngine.Debug.Log(message);
    }

    /// <summary>릴리스에서 인수 문자열 생성까지 생략하는 경고를 출력한다.</summary>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Warn(string message)
    {
        UnityEngine.Debug.LogWarning(message);
    }

    /// <summary>현재 측정 결과를 요청한 때에만 출력한다.</summary>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void PrintReport()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        for (int i = 0; i < _counts.Length; i++)
        {
            UnityEngine.Debug.Log($"Save {_names[i]}: count={_counts[i]}, totalMs={_milliseconds[i]:F3}");
        }
#endif
    }

    /// <summary>동일한 조건으로 비교 측정하도록 개발용 누적치를 초기화한다.</summary>
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Reset()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Array.Clear(_counts, 0, _counts.Length);
        Array.Clear(_milliseconds, 0, _milliseconds.Length);
#endif
    }
}

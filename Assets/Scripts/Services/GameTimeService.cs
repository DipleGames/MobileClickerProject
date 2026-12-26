using System;
using System.Globalization;
using UnityEngine;

/// <summary>서버에서 확인한 UTC와 실행 중 경과 시간을 공유하고 날짜별 권한은 확인된 한국 날짜까지만 연다.</summary>
public static class GameTimeService
{
    private const string LastConfirmedKey = "GameTime.LastConfirmedUtc"; // 계정별 진행과 분리한 이 기기의 마지막 온라인 시각이다.
    private const double RetrySeconds = 60d; // 시간 확인 실패 후 반복 요청 사이의 최소 간격이다.
    private const double RefreshSeconds = 6d * 3600d; // 장시간 실행 중 시계 오차를 보정할 간격이다.
    private static DateTimeOffset _anchorUtc; // 동기화 전에는 앱 시작 시각을, 이후에는 서버 UTC를 사용한다.
    private static double _anchorRealtime; // 기준 시각을 받은 순간의 일시정지와 무관한 실행 초다.
    private static KoreaCalendar _confirmedCalendar; // 연결이 끊겨도 이미 받은 날짜의 잔여 횟수는 유지한다.
    private static bool _connected; // 인터넷 연결 복구 시 다음 예약을 기다리지 않고 재조회한다.
    private static double _nextRequest; // 중복 조회와 실패 직후의 재요청을 막는다.
    private static double _nextRefresh; // 최근 동기화 이후 장시간 실행에 따른 재조회 시점이다.

    public static double Realtime => Time.realtimeSinceStartupAsDouble;
    public static bool IsSynchronized { get; private set; } // 이번 실행에서 실제 서버 응답을 받았는지 표시한다.
    public static DateTimeOffset UtcNow => GetUtcAt(Realtime);
    public static bool IsDatePending => !IsSynchronized || new KoreaCalendar(UtcNow).Day != _confirmedCalendar.Day;
    public static KoreaCalendar Calendar
    {
        get
        {
            KoreaCalendar current = new(UtcNow);
            return IsSynchronized && current.Day == _confirmedCalendar.Day ? current : _confirmedCalendar;
        }
    }
    public static event Action FirstSynchronized; // 로비 진입 후에 시각이 도착하면 보류한 보상을 다시 계산한다.

    /// <summary>이전 실행의 구독을 비우고 오프라인 재실행에 사용할 마지막 확인 날짜를 복원한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeClock()
    {
        _anchorRealtime = Realtime;
        _anchorUtc = DateTimeOffset.UtcNow;
        _confirmedCalendar = default;
        IsSynchronized = false;
        _connected = false;
        _nextRequest = 0d;
        _nextRefresh = 0d;
        FirstSynchronized = null;
        if (DateTimeOffset.TryParseExact(PlayerPrefs.GetString(LastConfirmedKey), "O", CultureInfo.InvariantCulture,
            DateTimeStyles.AdjustToUniversal, out DateTimeOffset confirmed))
        {
            _confirmedCalendar = new KoreaCalendar(confirmed);
            if (confirmed > _anchorUtc)
            {
                _anchorUtc = confirmed;
            }
        }

        RemoteConfigManager.ServerTimeReceived -= ApplyServerTime;
        RemoteConfigManager.ServerTimeReceived += ApplyServerTime;
    }

    /// <summary>동기화 전 로비에 진입한 경우에도 실행 초를 기준으로 진입 당시의 UTC를 역산한다.</summary>
    public static DateTimeOffset GetUtcAt(double realtime)
    {
        return _anchorUtc.AddSeconds(realtime - _anchorRealtime);
    }

    /// <summary>기존 연결 감시 주기에서 최초 접속, 재연결, 앱 복귀 및 한국 날짜 변경에 맞춰 재조회한다.</summary>
    internal static void CheckConnection(bool connected, bool resumed)
    {
        bool reconnected = connected && !_connected;
        _connected = connected;
        if (!connected)
        {
            return;
        }

        double now = Realtime;
        if (!resumed && !reconnected && (now < _nextRequest || (!IsDatePending && now < _nextRefresh)))
        {
            return;
        }
        _nextRequest = now + RetrySeconds;
        RemoteConfigManager.RequestServerTime();
    }

    /// <summary>실제 온라인 응답만 새 기준으로 삼고 한국 날짜가 바뀌면 다음 오프라인 실행에 사용할 날짜를 남긴다.</summary>
    private static void ApplyServerTime(DateTimeOffset utc)
    {
        bool first = !IsSynchronized;
        _anchorRealtime = Realtime;
        _anchorUtc = utc;
        _nextRefresh = _anchorRealtime + RefreshSeconds;
        _nextRequest = _anchorRealtime;
        _connected = true;
        IsSynchronized = true;

        KoreaCalendar calendar = new(utc);
        if (first || calendar.Day != _confirmedCalendar.Day)
        {
            PlayerPrefs.SetString(LastConfirmedKey, utc.ToString("O", CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }
        _confirmedCalendar = calendar;
        if (first)
        {
            FirstSynchronized?.Invoke();
        }
    }
}

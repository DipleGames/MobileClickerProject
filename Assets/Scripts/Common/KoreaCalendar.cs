using System;

/// <summary>출석과 던전이 같은 시각을 기준으로 한국 날짜와 다음 초기화 시각을 계산한다.</summary>
public readonly struct KoreaCalendar
{
    public const int DaysPerWeek = 7; // 서기 1년 1월 1일이 월요일이므로 7일마다 새 주가 시작된다.
    public const int SecondsPerDay = 24 * 60 * 60; // 주간 초기화까지 남은 온전한 날짜를 초로 환산한다.
    private static readonly TimeSpan _koreaOffset = TimeSpan.FromHours(9); // 기기 시간대와 독립적인 한국 표준시다.

    public int Day { get; }
    public int SecondsUntilMidnight { get; }
    public int SecondsUntilMonday => SecondsUntilMidnight + (DaysPerWeek - 1 - Day % DaysPerWeek) * SecondsPerDay;

    /// <summary>주어진 시각을 한국 날짜의 일수와 다음 자정까지 올림한 초로 변환한다.</summary>
    public KoreaCalendar(DateTimeOffset now)
    {
        DateTimeOffset local = now.ToOffset(_koreaOffset);
        Day = (int)(local.Ticks / TimeSpan.TicksPerDay);
        SecondsUntilMidnight = (int)Math.Ceiling((TimeSpan.FromDays(1) - local.TimeOfDay).TotalSeconds);
    }
}

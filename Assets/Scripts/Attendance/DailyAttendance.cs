using System;

/// <summary>한국 시간의 월요일부터 일요일까지 매일 해당 요일의 보상만 한 번 지급한다.</summary>
public sealed class DailyAttendance
{
    public const int CycleLength = KoreaCalendar.DaysPerWeek; // 보상표는 월요일부터 일요일까지 고정된 순서다.
    private static readonly string[] _weekdayNames = { "월요일", "화요일", "수요일", "목요일", "금요일", "토요일", "일요일" }; // 보상표와 화면이 공유하는 요일명이다.
    private readonly AttendanceRewardTable _rewards; // 로비의 표시와 수령이 공유하는 보상표다.
    private readonly SaveData _profile; // 현재 보상표에 표시할 프로필의 저장 상태다.
    private readonly Func<DateTimeOffset> _utcNow; // 요일 판정과 남은 시간 계산에서 같은 시계를 사용한다.
    private readonly int _date; // 보상표에 표시한 한국 날짜를 자정 직후의 수령 요청과 구분한다.

    private KoreaCalendar KoreaNow => _utcNow == null ? GameTimeService.Calendar : new KoreaCalendar(_utcNow());
    public bool HasConfirmedDate => _date > 0;
    public bool IsDatePending => _utcNow == null && GameTimeService.IsDatePending;
    public int TodayWeekday => _date % CycleLength + 1;
    public bool IsCurrentDate => _date == GetToday();
    public bool HasClaimedToday => _date > 0 && _date == _profile.lastAttendanceDay;
    public bool CanClaim => HasConfirmedDate && IsCurrentDate && _date > _profile.lastAttendanceDay &&
        RewardGiver.CanGrant(_profile, GetReward(TodayWeekday));

    /// <summary>선택한 프로필의 보상표를 현재 한국 날짜에 연결한다. 시계를 지정하지 않으면 공통 시계가 확인한 날짜를 사용한다.</summary>
    internal DailyAttendance(SaveData data, AttendanceRewardTable rewards, Func<DateTimeOffset> utcNow = null)
    {
        _profile = data ?? new SaveData();
        _rewards = rewards;
        _utcNow = utcNow;
        _date = GetToday();
    }

    /// <summary>월요일 1부터 일요일 7까지의 보상 칸에 해당하는 요일을 반환한다.</summary>
    public static string GetWeekdayName(int weekday)
    {
        return _weekdayNames[weekday - 1];
    }

    /// <summary>활성화된 보상표에서 지정한 요일에 표시하고 지급할 보상을 조회한다.</summary>
    public PlayerReward GetReward(int weekday)
    {
        return _rewards.GetReward(weekday);
    }

    /// <summary>이번 주에 실제로 수령한 요일만 완료로 표시한다.</summary>
    public bool HasClaimedWeekday(int weekday)
    {
        return weekday >= 1 && weekday <= CycleLength && (GetWeeklyClaims() & (1 << (weekday - 1))) != 0;
    }

    /// <summary>월요일이 지나면 이전 주 기록을 제외하고 구버전 기록에서는 마지막 수령일만 인정한다.</summary>
    private int GetWeeklyClaims()
    {
        int lastDay = _profile.lastAttendanceDay;
        if (lastDay == 0 || lastDay / CycleLength != _date / CycleLength)
        {
            return 0;
        }

        return _profile.attendanceWeekMask != 0 ? _profile.attendanceWeekMask : 1 << (lastDay % CycleLength);
    }

    /// <summary>화면 날짜와 저장 기록이 여전히 같을 때만 오늘의 보상을 지급하고 이번 주 수령 요일을 기록한다.</summary>
    internal bool TryApplyReward(SaveData data)
    {
        if (!IsCurrentDate || _date <= data.lastAttendanceDay || _profile.lastAttendanceDay != data.lastAttendanceDay ||
            _profile.attendanceWeekMask != data.attendanceWeekMask || _profile.attendanceClaimedDays != data.attendanceClaimedDays ||
            _profile.saveRevision != data.saveRevision || !RewardGiver.TryGrant(data, GetReward(TodayWeekday)))
        {
            return false;
        }

        data.attendanceWeekMask = GetWeeklyClaims() | (1 << (TodayWeekday - 1));
        data.attendanceClaimedDays = 0;
        data.lastAttendanceDay = _date;
        return true;
    }

    /// <summary>보상 판정에 쓰는 시계에서 다음 한국 자정까지 남은 초를 올림한다.</summary>
    public int GetSecondsUntilReset()
    {
        return KoreaNow.SecondsUntilMidnight;
    }

    /// <summary>월요일인 서기 1년 1월 1일부터 지난 일수를 구한다. 7로 나눈 몫은 주, 나머지는 월요일 기준 요일이다.</summary>
    private int GetToday()
    {
        return KoreaNow.Day;
    }
}

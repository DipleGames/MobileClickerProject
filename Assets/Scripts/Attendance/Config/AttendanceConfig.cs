using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Attendance/Attendance Config")]
public sealed class AttendanceConfig : ScriptableObject
{
    [Header("월요일부터 일요일까지 순서대로 지급")]
    [SerializeField] private PlayerReward[] _rewards = new PlayerReward[DailyAttendance.CycleLength]; // 표시와 지급에 공통으로 쓰는 요일별 보상이다.

    /// <summary>월요일 1부터 일요일 7까지의 기본 보상을 조회한다.</summary>
    public PlayerReward GetReward(int day)
    {
        return day >= 1 && day <= _rewards.Length ? _rewards[day - 1] : default;
    }

#if UNITY_EDITOR
    /// <summary>인스펙터에서 보상 목록의 길이를 고정된 출석 주기에 맞춘다.</summary>
    private void OnValidate()
    {
        if (_rewards.Length != DailyAttendance.CycleLength)
        {
            Array.Resize(ref _rewards, DailyAttendance.CycleLength);
        }
    }
#endif
}

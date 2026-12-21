using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>월요일부터 일요일까지 모든 요일에 유효한 보상이 지정된 경우에만 원격 보상표를 적용한다.</summary>
public sealed class AttendanceRewardTable
{
    public const string RemoteKey = "attendance_rewards_v1"; // Unity Remote Config에서 관리하는 7일 보상표의 JSON 키다.
    private readonly AttendanceConfig _defaults; // 연결 실패나 설정 누락 시 사용하는 로비의 기본 에셋이다.
    private PlayerReward[] _remoteRewards; // 표시와 실제 지급에 공통으로 쓰는 검증된 보상 목록이다.

    /// <summary>원격 응답을 기다리지 않고 로컬 보상표로 출석을 시작한다.</summary>
    public AttendanceRewardTable(AttendanceConfig defaults)
    {
        _defaults = defaults;
    }

    /// <summary>월요일 1부터 일요일 7까지 현재 적용한 보상표에서 해당 보상을 조회한다.</summary>
    public PlayerReward GetReward(int day)
    {
        if (day < 1 || day > DailyAttendance.CycleLength)
        {
            return default;
        }

        return _remoteRewards == null ? _defaults.GetReward(day) : _remoteRewards[day - 1];
    }

    /// <summary>월요일부터 요일 순서대로 전체 보상을 확인하고 한 항목이라도 잘못되면 기존 보상표를 유지한다.</summary>
    public bool TryApplyJson(string json, out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "출석 설정이 비어 있습니다.";
            return false;
        }

        JObject root;
        try
        {
            root = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        }
        catch (JsonException)
        {
            error = "출석 설정의 JSON 형식을 확인하세요.";
            return false;
        }

        if (root.Count != 1 || root["days"] is not JArray days || days.Count != DailyAttendance.CycleLength)
        {
            error = $"days에 월요일부터 일요일 순으로 {DailyAttendance.CycleLength}개 보상을 입력하세요.";
            return false;
        }

        var rewards = new PlayerReward[DailyAttendance.CycleLength];
        for (int i = 0; i < rewards.Length; i++)
        {
            if (days[i] is not JObject entry || !RewardJson.TryReadReward(entry, out rewards[i]))
            {
                error = $"{DailyAttendance.GetWeekdayName(i + 1)} 보상의 itemId와 amount 또는 gold를 확인하세요. 등록된 ID와 양의 정수만 사용할 수 있습니다.";
                return false;
            }
        }

        _remoteRewards = rewards;
        return true;
    }
}

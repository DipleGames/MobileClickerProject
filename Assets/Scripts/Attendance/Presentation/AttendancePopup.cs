using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>월요일부터 일요일까지의 출석 상태를 표시하고 오늘의 보상 수령 요청을 전달한다.</summary>
public sealed class AttendancePopup : Popup
{
    [Serializable]
    private struct RewardSlot
    {
        public Image Frame; // 오늘의 보상 칸을 강조하는 테두리다.
        public Image Icon; // 요일별 재화 그림이다.
        public TextMeshProUGUI Day; // 요일과 수령 여부다.
        public TextMeshProUGUI Reward; // 보상 이름과 수량이다.
    }

    [SerializeField] private Button _openButton; // 로비의 출석 버튼이다.
    [SerializeField] private GameObject _badge; // 받을 보상이 있을 때만 표시한다.
    [SerializeField] private Button _closeButton; // 보상을 받지 않고 닫을 수 있는 버튼이다.
    [SerializeField] private Button _backdrop; // 팝업 밖의 로비 입력을 차단하고 창을 닫는다.
    [SerializeField] private Button _claimButton; // 오늘 보상을 받는 버튼이다.
    [SerializeField] private TextMeshProUGUI _claimLabel; // 수령할 보상과 완료 상태를 표시한다.
    [SerializeField] private TextMeshProUGUI _countdownLabel; // 다음 출석 갱신까지 남은 시·분·초를 표시한다.
    [SerializeField] private RewardSlot[] _slots; // 씬에 월요일부터 일요일 순으로 배치한 보상 칸이다.
    [SerializeField] private Sprite _goldIcon; // 골드 보상 그림이다.

    private DailyAttendance _attendance; // 로비에서 선택이 끝난 프로필의 출석 기록이다.
    private bool _claimed; // 마지막으로 표시한 오늘의 수령 여부다.
    private bool _available; // 마지막으로 표시한 수령 가능 여부다.
    private int _displayedSeconds = -1; // 팝업 열기와 주기 갱신이 겹칠 때 같은 초를 다시 표시하지 않는다.

    public event Action<DailyAttendance> ClaimRequested; // 화면에 표시한 보상의 수령을 로비에 요청한다.
    public event Action DateChanged; // 한국 날짜가 바뀌면 로비에 보상표와 수령 기록 갱신을 요청한다.
    public bool IsOpen => overlay.activeSelf;

    /// <summary>프로필을 확인하는 동안에는 팝업과 알림을 닫고 선택이 끝나면 이번 주의 출석 상태를 표시한다.</summary>
    public void SetAttendance(DailyAttendance attendance)
    {
        _attendance = attendance;
        _openButton.interactable = attendance != null;
        if (attendance == null)
        {
            _badge.SetActive(false);
            if (overlay.activeSelf)
            {
                Close();
            }
            return;
        }

        UpdateDisplay();
    }

    /// <summary>로비의 출석 버튼과 팝업 입력을 연결하고 날짜 확인을 시작한다.</summary>
    private void OnEnable()
    {
        _openButton.onClick.AddListener(Open);
        _closeButton.onClick.AddListener(Close);
        _backdrop.onClick.AddListener(Close);
        _claimButton.onClick.AddListener(HandleClaimButtonClicked);
        SetAttendance(_attendance);
        StartCoroutine(WatchAvailabilityRoutine());
    }

    /// <summary>로비 출석 화면의 입력 구독과 날짜 확인을 종료한다.</summary>
    private void OnDisable()
    {
        _openButton.onClick.RemoveListener(Open);
        _closeButton.onClick.RemoveListener(Close);
        _backdrop.onClick.RemoveListener(Close);
        _claimButton.onClick.RemoveListener(HandleClaimButtonClicked);
        StopAllCoroutines();
    }

    /// <summary>미수령 상태로 자정을 넘겨도 새 요일을 표시하고 같은 날에는 필요한 표시만 갱신한다.</summary>
    private IEnumerator WatchAvailabilityRoutine()
    {
        var interval = new WaitForSecondsRealtime(1f);
        while (true)
        {
            yield return interval;
            if (_attendance == null)
            {
                continue;
            }
            if (!_attendance.IsCurrentDate)
            {
                DateChanged?.Invoke();
            }
            else if (_claimed != _attendance.HasClaimedToday || _available != _attendance.CanClaim)
            {
                UpdateDisplay();
            }
            else if (overlay.activeSelf)
            {
                UpdateCountdown();
            }
        }
    }

    /// <summary>날짜 확인이 필요하면 연결을 안내하고, 확인 후에는 다음 출석 갱신까지 남은 시간을 표시한다.</summary>
    private void UpdateCountdown()
    {
        if (_attendance.IsDatePending)
        {
            _displayedSeconds = -1;
            _countdownLabel.text = "날짜 갱신을 위해 인터넷에 연결하세요";
            return;
        }

        int seconds = _attendance.GetSecondsUntilReset();
        if (_displayedSeconds == seconds)
        {
            return;
        }

        _displayedSeconds = seconds;
        _countdownLabel.SetText("다음 갱신까지 {0:00}시간 {1:00}분 {2:00}초", seconds / 3600, seconds / 60 % 60, seconds % 60);
    }

    /// <summary>앱 복귀 직후에도 지난 날짜가 남지 않도록 보상표를 갱신하고 공용 팝업을 연다.</summary>
    public override void Open()
    {
        if (_attendance != null && !_attendance.IsCurrentDate)
        {
            DateChanged?.Invoke();
        }
        if (_attendance == null)
        {
            return;
        }

        base.Open();
        UpdateDisplay();
    }

    /// <summary>날짜가 바뀐 첫 입력은 표시만 갱신하고 같은 날짜의 수령 요청만 로비에 전달한다.</summary>
    private void HandleClaimButtonClicked()
    {
        if (_attendance == null)
        {
            return;
        }
        if (!_attendance.IsCurrentDate)
        {
            DateChanged?.Invoke();
            return;
        }
        if (_attendance.CanClaim)
        {
            ClaimRequested?.Invoke(_attendance);
        }
    }

    /// <summary>출석 알림과 요일별 보상을 갱신하고 날짜 확인과 수령 상태에 맞춰 버튼을 표시한다.</summary>
    private void UpdateDisplay()
    {
        _claimed = _attendance.HasClaimedToday;
        _available = _attendance.CanClaim;
        _badge.SetActive(_available);
        if (!overlay.activeSelf)
        {
            return;
        }

        UpdateCountdown();
        int today = _attendance.HasConfirmedDate ? _attendance.TodayWeekday : 0;
        for (int i = 0; i < _slots.Length; i++)
        {
            UpdateSlot(_slots[i], i + 1, today);
        }

        _claimButton.interactable = _available;
        _claimLabel.color = _available ? new Color32(255, 241, 218, 255) : new Color32(198, 186, 207, 255);
        if (!_attendance.HasConfirmedDate)
        {
            _claimLabel.text = "시간 확인 대기";
        }
        else if (_claimed)
        {
            _claimLabel.text = "수령완료";
        }
        else
        {
            _claimLabel.text = _available ? $"{_attendance.GetReward(today).GetLabel()} 받기" : "수령 불가";
        }
    }

    /// <summary>수령한 날을 먼저 구분하고 나머지 보상은 기한 종료, 오늘, 기본 상태에 맞춰 표시한다.</summary>
    private void UpdateSlot(RewardSlot slot, int weekday, int todayWeekday)
    {
        PlayerReward reward = _attendance.GetReward(weekday);
        string name = DailyAttendance.GetWeekdayName(weekday);
        Color frameColor;
        Color iconColor;
        string dayText;
        Color dayColor;
        Color rewardColor;
        if (_attendance.HasClaimedWeekday(weekday))
        {
            frameColor = new Color32(109, 103, 120, 255);
            iconColor = new Color32(165, 160, 178, 255);
            dayText = $"{name}  완료";
            dayColor = new Color32(188, 177, 197, 255);
            rewardColor = new Color32(169, 161, 180, 255);
        }
        else if (weekday < todayWeekday)
        {
            frameColor = new Color32(109, 103, 120, 255);
            iconColor = new Color32(255, 255, 255, 65);
            dayText = $"{name}  종료";
            dayColor = new Color32(169, 161, 180, 255);
            rewardColor = new Color32(169, 161, 180, 255);
        }
        else if (weekday == todayWeekday)
        {
            frameColor = Color.white;
            iconColor = Color.white;
            dayText = $"{name}  오늘";
            dayColor = new Color32(255, 213, 104, 255);
            rewardColor = new Color32(255, 219, 136, 255);
        }
        else
        {
            frameColor = new Color32(158, 148, 158, 255);
            iconColor = Color.white;
            dayText = name;
            dayColor = new Color32(216, 199, 178, 255);
            rewardColor = new Color32(255, 242, 215, 255);
        }

        slot.Frame.color = frameColor;
        if (reward.Type == PlayerRewardType.Gold)
        {
            slot.Icon.sprite = _goldIcon;
        }
        else
        {
            slot.Icon.sprite = reward.Item != null ? reward.Item.Icon : null;
        }
        slot.Icon.enabled = slot.Icon.sprite != null;
        slot.Icon.color = iconColor;
        slot.Day.text = dayText;
        slot.Day.color = dayColor;
        slot.Reward.text = reward.GetLabel();
        slot.Reward.color = rewardColor;
    }
}

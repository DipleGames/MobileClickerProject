using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비와 일시정지가 공유하는 랭킹·출석·우편·공지 화면이다. 저장과 프로필 갱신은 화면을 연 쪽에 요청한다.</summary>
public sealed class CommunityMenu : MonoBehaviour
{
    internal delegate bool SaveReward(Func<SaveData, bool> applyReward);

    [SerializeField] private Button _leaderboardButton; // Google Play 최고 스테이지 랭킹을 여는 버튼이다.
    [SerializeField] private AttendanceConfig _attendanceConfig; // 원격 보상표가 없거나 유효하지 않을 때 사용할 기본 보상표다.
    [SerializeField] private AttendancePopup _attendancePopup; // 현재 프로필의 출석 알림과 수령 화면이다.
    [SerializeField] private InboxPopup _inboxPopup; // 현재 프로필의 우편 보상과 수령 내역이다.
    [SerializeField] private NoticePopup _noticePopup; // 보상과 분리해 전체 공지 목록과 본문을 표시한다.
    private SaveReward _saveReward; // 현재 씬이 관리하는 저장본에 보상과 수령 기록을 함께 반영한다.
    private Action _refreshProfile; // 날짜 변경과 수령 실패 시 현재 프로필로 화면을 다시 채운다.
    private Action<string> _showFeedback; // 각 씬의 안내 영역에 오류를 표시한다.
    private AttendanceRewardTable _attendanceRewards; // 계정별 진행 기록과 분리된 오늘의 월~일 보상표다.
    private Coroutine _inboxLoading; // 공지와 우편함을 다시 열거나 메뉴를 떠나면 이전 응답을 무시한다.
    private Coroutine _rewardLoading; // 날짜가 바뀌거나 메뉴를 떠나면 이전 응답의 적용을 취소한다.

    /// <summary>화면을 열 때 해당 씬의 저장 경로와 안내를 연결하고 원격 보상표와 소식을 요청한다.</summary>
    internal void Bind(SaveReward saveReward, Action refreshProfile, Action<string> showFeedback)
    {
        _saveReward = saveReward;
        _refreshProfile = refreshProfile;
        _showFeedback = showFeedback;
        _leaderboardButton.onClick.AddListener(HandleLeaderboardRequested);
        _attendancePopup.ClaimRequested += HandleClaimRequested;
        _attendancePopup.DateChanged += HandleAttendanceDateChanged;
        _inboxPopup.RefreshRequested += RefreshInbox;
        _inboxPopup.ClaimRequested += LoadInbox;
        _noticePopup.RefreshRequested += RefreshInbox;
        LoadSettings();
    }

    /// <summary>창을 닫거나 프로필을 떠날 때 이전 요청의 적용을 막고 모든 구독을 해제한다.</summary>
    internal void Unbind()
    {
        if (_leaderboardButton != null)
        {
            _leaderboardButton.onClick.RemoveListener(HandleLeaderboardRequested);
        }
        if (_rewardLoading != null)
        {
            StopCoroutine(_rewardLoading);
            _rewardLoading = null;
        }
        if (_inboxLoading != null)
        {
            StopCoroutine(_inboxLoading);
            _inboxLoading = null;
        }
        if (_inboxPopup != null)
        {
            _inboxPopup.RefreshRequested -= RefreshInbox;
            _inboxPopup.ClaimRequested -= LoadInbox;
            _inboxPopup.SetProfile(null);
        }
        if (_noticePopup != null)
        {
            _noticePopup.RefreshRequested -= RefreshInbox;
            _noticePopup.SetAvailable(false);
        }
        if (_attendancePopup != null)
        {
            _attendancePopup.ClaimRequested -= HandleClaimRequested;
            _attendancePopup.DateChanged -= HandleAttendanceDateChanged;
            _attendancePopup.SetAttendance(null);
        }
        _saveReward = null;
        _refreshProfile = null;
        _showFeedback = null;
    }

    /// <summary>현재 수령 기록을 공용 팝업과 알림에 반영하고 유효한 프로필이 없으면 입력을 잠근다.</summary>
    internal void SetProfile(SaveData data)
    {
        _attendancePopup.SetAttendance(data == null ? null : new DailyAttendance(data, _attendanceRewards));
        _inboxPopup.SetProfile(data);
        _noticePopup.SetAvailable(data != null);
    }

    /// <summary>메뉴 진입 또는 날짜 변경 시 출석 기본표를 준비하고 공지와 우편 목록도 함께 요청한다.</summary>
    private void LoadSettings()
    {
        if (_rewardLoading != null)
        {
            StopCoroutine(_rewardLoading);
        }
        _attendanceRewards = new AttendanceRewardTable(_attendanceConfig);
        Task<string> request = RemoteConfigManager.FetchJsonAsync(AttendanceRewardTable.RemoteKey);
        _rewardLoading = StartCoroutine(ApplyAttendanceRewardsRoutine(request));
        LoadInbox(null);
    }

    /// <summary>한국 자정이 지나면 예약된 보상표를 다시 요청하고 선택된 프로필의 새 요일을 표시한다.</summary>
    private void HandleAttendanceDateChanged()
    {
        LoadSettings();
        _refreshProfile();
    }

    /// <summary>수령 전에 본 보상이 바뀌지 않도록 열린 팝업이 닫힌 뒤에만 원격 보상표를 적용한다.</summary>
    private IEnumerator ApplyAttendanceRewardsRoutine(Task<string> request)
    {
        yield return new WaitUntil(() => request.IsCompleted);
        if (request.Status != TaskStatus.RanToCompletion || request.Result == null)
        {
            _rewardLoading = null;
            yield break;
        }
        if (_attendancePopup.IsOpen)
        {
            yield return new WaitUntil(() => !_attendancePopup.IsOpen);
        }

        _rewardLoading = null;
        if (!_attendanceRewards.TryApplyJson(request.Result, out string error))
        {
            Debug.LogWarning($"기본 출석 보상표를 유지합니다. {error}");
            yield break;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"출석 보상표 적용 완료 ({AttendanceRewardTable.RemoteKey})");
#endif
    }

    /// <summary>우편함과 공지사항 중 어느 창을 열어도 한 요청으로 두 목록을 갱신한다.</summary>
    private void RefreshInbox()
    {
        LoadInbox(null);
    }

    /// <summary>메뉴 진입, 팝업 열기와 우편 수령 시 마지막 요청의 응답만 적용한다.</summary>
    private void LoadInbox(MailClaim claim)
    {
        if (_inboxLoading != null)
        {
            StopCoroutine(_inboxLoading);
        }
        _inboxPopup.BeginLoading();
        _noticePopup.BeginLoading();
        _inboxLoading = StartCoroutine(LoadInboxRoutine(claim));
    }

    /// <summary>최신 목록을 각각 표시하고 요청한 우편이 여전히 게시 중일 때만 현재 프로필에 지급한다.</summary>
    private IEnumerator LoadInboxRoutine(MailClaim claim)
    {
        Task<InboxConfig> request = InboxConfig.FetchAsync();
        yield return new WaitUntil(() => request.IsCompleted);
        _inboxLoading = null;
        InboxConfig config = request.Status == TaskStatus.RanToCompletion ? request.Result : null;
        _inboxPopup.SetMessages(config?.Mails, config == null);
        _noticePopup.SetMessages(config?.Notices, config == null);
        if (config == null || claim == null || !_inboxPopup.IsOpen)
        {
            yield break;
        }
        if (!claim.IsPublished(config.Mails))
        {
            _showFeedback("우편이 변경되었거나 종료되었습니다. 다시 확인해 주세요.");
            yield break;
        }
        if (!_saveReward(claim.TryApplyRewards))
        {
            _refreshProfile();
            _showFeedback("우편을 받지 못했습니다. 보유량과 저장 상태를 확인해 주세요.");
            yield break;
        }
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>수령 직전에 계정과 날짜를 확인하고 로컬 저장에 성공한 뒤에만 보상음을 재생한다.</summary>
    private void HandleClaimRequested(DailyAttendance attendance)
    {
        if (_saveReward(attendance.TryApplyReward))
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
            return;
        }

        _attendancePopup.Close();
        if (!attendance.IsCurrentDate)
        {
            HandleAttendanceDateChanged();
            return;
        }
        _refreshProfile();
        _showFeedback("출석 보상을 저장하지 못했습니다. 저장 상태를 확인해주세요.");
    }

    /// <summary>
    /// 인증된 경우 랭킹을 열고, 인증 전이면 안내 메시지를 표시한다.
    /// </summary>
    private void HandleLeaderboardRequested()
    {
        GooglePlayManager googlePlayManager = GooglePlayManager.Instance;
        if (googlePlayManager == null || !googlePlayManager.IsAuthenticated)
        {
            _showFeedback("Google Play Games 연결 후 다시 눌러주세요.");
            return;
        }

        googlePlayManager.ShowHighestStageLeaderboard();
    }
}

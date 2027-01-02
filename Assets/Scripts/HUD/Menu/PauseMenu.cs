using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>일시정지 창이 열려 있는 동안에만 현재 전투 프로필과 공용 메뉴를 연결한다.</summary>
public sealed class PauseMenu : MonoBehaviour
{
    [SerializeField] private CommunityMenu _communityMenu; // 로비와 동일한 네 버튼 및 하위 팝업이다.
    [SerializeField] private GameObject _feedback; // 보상 저장 실패나 로그인 필요 안내 영역이다.
    [SerializeField] private TMP_Text _feedbackText; // 전투를 멈춘 상태에서 보여 줄 안내 문구다.
    private SaveManager _saves; // 메뉴를 열 때 선택돼 있던 전투 저장 관리자다.
    private string _playerId; // 우편 조회 도중 다른 프로필로 넘어가면 수령을 막는다.
    private Coroutine _dismiss; // 가장 최근 안내만 자동으로 닫는다.
    private bool _rewardsBlocked; // 메뉴를 연 동안 저장 제한이 바뀔 때만 보상 화면을 갱신한다.

    /// <summary>전투 중 열 때마다 수령 기록을 읽고 저장 상태와 원격 소식, 날짜 갱신을 연결한다.</summary>
    private void OnEnable()
    {
        _saves = SaveManager.Instance;
        _playerId = _saves.PlayerId;
        _feedback.SetActive(false);
        _communityMenu.Bind(TryClaimReward, RefreshProfile, ShowFeedback);
        _saves.CloudSaveService.OnStatusChanged += HandleCloudStatusChanged;
        GameTimeService.FirstSynchronized += RefreshProfile;
        RefreshProfile();
    }

    /// <summary>재개 또는 로비 이동 시 저장과 날짜 구독을 해제하고 남은 안내와 하위 창을 닫는다.</summary>
    private void OnDisable()
    {
        GameTimeService.FirstSynchronized -= RefreshProfile;
        if (_saves != null)
        {
            _saves.CloudSaveService.OnStatusChanged -= HandleCloudStatusChanged;
        }
        if (_communityMenu != null)
        {
            _communityMenu.Unbind();
        }
        if (_dismiss != null)
        {
            StopCoroutine(_dismiss);
            _dismiss = null;
        }
    }

    /// <summary>외부 랭킹이나 백그라운드에서 돌아오면 그 사이 저장된 진행 번호를 다시 읽는다.</summary>
    private void OnApplicationPause(bool paused)
    {
        if (!paused && isActiveAndEnabled && _saves != null)
        {
            RefreshProfile();
        }
    }

    /// <summary>저장 제한이 시작되거나 해제되면 열린 메뉴의 보상 수령 상태를 갱신한다.</summary>
    private void HandleCloudStatusChanged(string message)
    {
        if (_rewardsBlocked != _saves.CloudSaveService.BlocksProgressChanges)
        {
            RefreshProfile();
        }
    }

    /// <summary>같은 전투 프로필이고 저장 제한이 없는 동안만 보상 수령을 허용한다.</summary>
    private bool IsProfileCurrent()
    {
        return _saves != null && _saves.PlayerId == _playerId && _saves.CanUseBattleRewards &&
            GameManager.Instance != null && GameManager.Instance.IsGameInitialized;
    }

    /// <summary>저장 제한 상태를 기억하고 사용 가능한 전투 프로필의 보상 기록만 표시한다.</summary>
    private void RefreshProfile()
    {
        _rewardsBlocked = _saves.CloudSaveService.BlocksProgressChanges;
        _communityMenu.SetProfile(IsProfileCurrent() ? BattleRewardService.GetProfile(_saves) : null);
    }

    /// <summary>같은 프로필에서 전투 보상 수령이 확정된 뒤에만 보유량과 알림을 갱신한다.</summary>
    private bool TryClaimReward(Func<SaveData, bool> applyReward)
    {
        if (!IsProfileCurrent() || !BattleRewardService.TryClaimReward(_saves, applyReward, out SaveData saved))
        {
            return false;
        }
        _communityMenu.SetProfile(saved);
        return true;
    }

    /// <summary>로비 복귀 저장이 실패하면 일시정지를 유지하고 같은 버튼으로 재시도할 수 있게 안내한다.</summary>
    public void HandleReturnToLobbyClicked()
    {
        if (!GameManager.Instance.TryReturnToLobby())
        {
            ShowFeedback("저장에 실패했어요. ‘로비로’를 다시 눌러 주세요.");
        }
    }

    /// <summary>일시정지 중에도 가장 최근 안내가 일정 시간 보이도록 표시 시간을 갱신한다.</summary>
    private void ShowFeedback(string message)
    {
        if (_dismiss != null)
        {
            StopCoroutine(_dismiss);
        }
        _feedbackText.text = message;
        _feedback.SetActive(true);
        _dismiss = StartCoroutine(HideFeedbackRoutine());
    }

    /// <summary>전투 시간에 영향을 주지 않고 실제 시간으로 안내를 닫는다.</summary>
    private IEnumerator HideFeedbackRoutine()
    {
        yield return new WaitForSecondsRealtime(2.5f);
        _feedback.SetActive(false);
        _dismiss = null;
    }
}

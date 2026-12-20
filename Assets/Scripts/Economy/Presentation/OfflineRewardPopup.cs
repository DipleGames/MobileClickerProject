using BreakInfinity;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OfflineRewardPopup : Popup
{
    [SerializeField] private TextMeshProUGUI _elapsedText; // 보상 계산에 반영한 시간이다.
    [SerializeField] private TextMeshProUGUI _rewardText; // 실제 지급한 골드 합계다.
    [SerializeField] private Button _confirmButton; // 광고 없이도 팝업을 닫을 수 있는 확인 버튼이다.
    [SerializeField] private Button _doubleButton; // 광고 시청으로 보상을 한 번 더 받는 버튼이다.
    [SerializeField] private TextMeshProUGUI _doubleButtonText; // 광고 준비 상태와 지급 결과를 표시한다.

    private AdManager _ads; // 팝업이 열린 동안 구독하는 광고 관리자다.
    private bool _bonusClaimed; // 다음 광고가 준비돼도 추가 지급을 막는다.

    /// <summary>기본 보상 확인과 광고 시청 버튼을 연결한다.</summary>
    private void Awake()
    {
        _confirmButton.onClick.AddListener(Close);
        _doubleButton.onClick.AddListener(HandleDoubleButtonClicked);
        overlay.SetActive(false);
    }

    /// <summary>이미 지급한 기본 보상과 적용 시간을 표시하고 광고 상태를 구독한다.</summary>
    public void Show(BigDouble reward, TimeSpan duration)
    {
        StopTrackingAds();
        _elapsedText.text = duration >= OfflineRewardCalculator.MaxDuration
            ? $"보상 시간  {duration.TotalHours:0}시간 (최대)"
            : $"보상 시간  {duration.Hours}시간 {duration.Minutes}분 {duration.Seconds}초";
        _rewardText.text = $"+{NumberFormatter.Format(reward)} 골드";
        _bonusClaimed = false;
        _ads = AdManager.Instance;
        if (_ads != null)
        {
            _ads.OnAdStateChanged += HandleAdStateChanged;
            HandleAdStateChanged(_ads.State);
        }
        else
        {
            _doubleButton.interactable = false;
            _doubleButtonText.text = "광고 이용 불가";
        }

        Open();
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>광고가 준비되면 시청을 요청하고 준비 실패 상태라면 다시 로드한다.</summary>
    private void HandleDoubleButtonClicked()
    {
        if (_bonusClaimed || _ads == null)
        {
            return;
        }

        if (_ads.CanRetryPreparation)
        {
            _ads.RequestReload();
        }
        else if (!_ads.TryShowRewardedAd(HandleRewardEarned))
        {
            HandleAdStateChanged(_ads.State);
        }
    }

    /// <summary>광고 보상 콜백에서만 추가 골드를 지급하고 팝업에 합계를 표시한다.</summary>
    private void HandleRewardEarned()
    {
        if (this == null || _bonusClaimed || !GoldManager.Instance.TryClaimOfflineBonus(out BigDouble bonus))
        {
            return;
        }

        _bonusClaimed = true;
        _rewardText.text = $"+{NumberFormatter.Format(bonus * 2)} 골드";
        _doubleButton.interactable = false;
        _doubleButtonText.text = "2배 지급 완료";
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>광고가 표시되는 동안에만 확인을 잠그고 준비 상태에 맞게 광고 버튼을 갱신한다.</summary>
    private void HandleAdStateChanged(AdState state)
    {
        StopAllCoroutines();
        _confirmButton.interactable = state != AdState.Showing;
        if (_bonusClaimed)
        {
            return;
        }

        bool canRetry = _ads.CanRetryPreparation;
        _doubleButton.interactable = _ads.CanShowAd || canRetry;
        if (canRetry)
        {
            _doubleButtonText.text = "2배 광고 재시도";
            return;
        }

        _doubleButtonText.text = state switch
        {
            AdState.Ready => "광고 보고 2배 받기",
            AdState.Showing => "광고 시청 중",
            AdState.ConsentRequired => "광고 이용 제한",
            AdState.InitializationFailed or AdState.Failed => "광고 준비 실패",
            _ => "2배 광고 준비 중"
        };

        if (state == AdState.ConsentRequired || state == AdState.InitializationFailed)
        {
            StartCoroutine(WaitForRetryRoutine());
        }
    }

    /// <summary>동의 또는 SDK 초기화 실패 후 재시도 대기 시간이 끝나면 버튼을 활성화한다.</summary>
    private IEnumerator WaitForRetryRoutine()
    {
        var interval = new WaitForSecondsRealtime(0.25f);
        while (_ads != null && !_ads.CanRetryPreparation)
        {
            yield return interval;
        }

        if (_ads != null)
        {
            _doubleButton.interactable = true;
            _doubleButtonText.text = "2배 광고 재시도";
        }
    }

    /// <summary>광고 상태 추적을 끝내고 팝업을 닫는다.</summary>
    public override void Close()
    {
        StopTrackingAds();
        base.Close();
    }

    /// <summary>씬 종료 시 열려 있던 팝업의 광고 상태 구독을 해제한다.</summary>
    private void OnDisable()
    {
        StopTrackingAds();
    }

    /// <summary>광고 상태 구독과 재시도 대기를 정리한다.</summary>
    private void StopTrackingAds()
    {
        StopAllCoroutines();
        if (_ads != null)
        {
            _ads.OnAdStateChanged -= HandleAdStateChanged;
            _ads = null;
        }
    }
}

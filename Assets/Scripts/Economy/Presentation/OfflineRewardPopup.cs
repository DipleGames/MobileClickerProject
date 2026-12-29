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
    [SerializeField] private TextMeshProUGUI _paymentStatusText; // 저장이 끝나 실제 지급된 보상의 상태다.
    [SerializeField] private TextMeshProUGUI _bonusHintText; // 광고 추가 지급과 저장 재시도를 구분해 안내한다.
    [SerializeField] private Button _confirmButton; // 광고 없이도 팝업을 닫을 수 있는 확인 버튼이다.
    [SerializeField] private Button _doubleButton; // 광고 시청으로 보상을 한 번 더 받는 버튼이다.
    [SerializeField] private TextMeshProUGUI _doubleButtonText; // 광고 준비 상태와 지급 결과를 표시한다.

    private AdManager _ads; // 팝업이 열린 동안 구독하는 광고 관리자다.
    private Func<bool> _saveBonus; // 같은 계정의 로비 저장에 광고 골드를 반영하는 요청이다.
    private BigDouble _reward; // 표시 중인 기본 지급액이다.
    private bool _adEarned; // 저장 재시도 시 광고를 다시 시청하지 않도록 한다.
    private bool _bonusClaimed; // 다음 광고가 준비돼도 추가 지급을 막는다.

    public event Action Closed; // 확인 후 대기 중이던 입장 요청을 다시 처리한다.
    public bool IsOpen => overlay.activeSelf;

    /// <summary>보상 창의 닫기 버튼과 광고 시청 버튼을 연결한다.</summary>
    private void Awake()
    {
        _confirmButton.onClick.AddListener(Close);
        _doubleButton.onClick.AddListener(HandleDoubleButtonClicked);
        // 이미 인증된 프로필의 로비가 먼저 열리는 경우에는 표시한 보상을 유지한다.
        if (_saveBonus == null)
        {
            overlay.SetActive(false);
        }
    }

    /// <summary>기본 지급액과 적용 시간을 표시하고 추가 보상 안내를 초기화한 뒤 광고 상태를 구독한다.</summary>
    public void Show(BigDouble reward, TimeSpan duration, Func<bool> saveBonus)
    {
        StopTrackingAds();
        _reward = reward;
        _saveBonus = saveBonus;
        _adEarned = false;
        _elapsedText.text = duration >= OfflineRewardCalculator.MaxDuration
            ? $"보상 시간  {duration.TotalHours:0}시간 (최대)"
            : $"보상 시간  {duration.Hours}시간 {duration.Minutes}분 {duration.Seconds}초";
        ShowPaidReward(reward, "기본 보상 지급 완료");
        _bonusHintText.text = "광고를 보면 같은 금액을 한 번 더 받아요.";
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

    /// <summary>저장된 골드 합계를 강조하고 함께 표시할 지급 상태를 갱신한다.</summary>
    private void ShowPaidReward(BigDouble amount, string status)
    {
        _rewardText.text = $"+{NumberFormatter.Format(amount)} <size=66%>골드</size>";
        _paymentStatusText.text = status;
    }

    /// <summary>광고가 준비되면 시청을 요청하고 준비 실패 상태라면 다시 로드한다.</summary>
    private void HandleDoubleButtonClicked()
    {
        if (_bonusClaimed || _ads == null)
        {
            return;
        }

        if (_adEarned)
        {
            SaveBonus();
            return;
        }

        Func<bool> pending = _saveBonus;
        if (_ads.CanRetryPreparation)
        {
            _ads.RequestReload();
        }
        else if (!_ads.TryShowRewardedAd(() => HandleRewardEarned(pending)))
        {
            HandleAdStateChanged(_ads.State);
        }
    }

    /// <summary>창을 닫거나 계정이 바뀐 뒤 도착한 광고 보상은 새 프로필에 적용하지 않는다.</summary>
    private void HandleRewardEarned(Func<bool> pending)
    {
        if (this == null || _bonusClaimed || pending == null || pending != _saveBonus)
        {
            return;
        }
        _adEarned = true;
        SaveBonus();
    }

    /// <summary>저장 성공 후 두 배 합계를 표시하고 실패하면 광고 없이 저장만 다시 시도하도록 안내한다.</summary>
    private void SaveBonus()
    {
        if (!_saveBonus())
        {
            _bonusHintText.text = "광고 시청을 마쳤어요. 보상 저장을 다시 시도해 주세요.";
            _doubleButtonText.text = "보상 저장 재시도";
            _doubleButton.interactable = true;
            return;
        }

        _bonusClaimed = true;
        ShowPaidReward(_reward * 2, "2배 보상 지급 완료");
        _bonusHintText.text = $"추가 보상 +{NumberFormatter.Format(_reward)} 골드를 받았어요.";
        _doubleButton.interactable = false;
        _doubleButtonText.text = "2배 지급 완료";
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
    }

    /// <summary>광고가 표시되는 동안에만 확인을 잠그고 준비 상태에 맞게 광고 버튼을 갱신한다.</summary>
    private void HandleAdStateChanged(AdState state)
    {
        StopAllCoroutines();
        _confirmButton.interactable = state != AdState.Showing;
        if (_bonusClaimed || _adEarned)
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
        if (!IsOpen)
        {
            return;
        }
        Dismiss();
        Closed?.Invoke();
    }

    /// <summary>저장 선택과 계정 변경 중에는 기존 창을 닫고 예약된 전투는 시작하지 않는다.</summary>
    internal void Dismiss()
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
        _saveBonus = null;
        StopAllCoroutines();
        if (_ads != null)
        {
            _ads.OnAdStateChanged -= HandleAdStateChanged;
            _ads = null;
        }
    }
}

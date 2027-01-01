using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

public sealed class AdMobService : IAdService
{
    private const double AdLifetimeSeconds = 3600d; // SDK 안내에 따른 캐시 광고의 최대 보관 시간이다.
    private double _loadedAt; // 광고 로드 완료 시점의 실제 경과 시간이다.
    private readonly string _adUnitId; // 플랫폼별 보상형 광고 단위 ID다.
    private RewardedAd _rewardedAd; // 한 번만 표시할 수 있는 광고 객체다.
    private bool _disposed; // 종료 후 도착한 SDK 콜백을 무시한다.
    public AdState State { get; private set; }
    public event Action<AdState> StateChanged; // 광고 상태 변경 알림이다.
    private bool _subscribed; // 동의 이벤트 중복 구독을 막는다.
    private int _loadVersion; // 권한 변경 이전 로드 결과를 폐기한다.
    public bool CanRetryPreparation => State == AdState.Failed || AdConsentService.CanRetryPreparation;

    /// <summary>
    /// 표시할 보상형 광고 단위 ID를 지정한다.
    /// </summary>
    public AdMobService(string adUnitId)
    {
        _adUnitId = adUnitId;
    }

    /// <summary>
    /// 앱 단위 동의 및 SDK 초기화 결과를 구독하고 첫 광고를 준비한다.
    /// </summary>
    public void Initialize()
    {
        if (_disposed || _subscribed)
        {
            return;
        }
        _subscribed = true;
        AdConsentService.StateChanged += HandleConsentChanged;
        SetState(AdState.Initializing);
        AdConsentService.Initialize();
        HandleConsentChanged();
    }

    /// <summary>동의가 변경되면 캐시를 폐기하거나 허용된 광고를 준비한다.</summary>
    private void HandleConsentChanged()
    {
        if (_disposed || State == AdState.Showing)
        {
            return;
        }
        if (!AdConsentService.CanRequestAds)
        {
            _loadVersion++;
            _rewardedAd?.Destroy();
            _rewardedAd = null;
            SetState(GetPreparationState());
            return;
        }
        if (!AdConsentService.IsSdkInitialized)
        {
            SetState(GetPreparationState());
            return;
        }
        if (AdConsentService.IsSdkInitialized && State != AdState.Ready && State != AdState.Loading)
        {
            LoadRewardedAd();
        }
    }

    /// <summary>동의 확인·폼·SDK 초기화와 실제 요청 제한을 구분한다.</summary>
    private AdState GetPreparationState()
    {
        if (AdConsentService.ConsentState == AdConsentService.ConsentCheckState.Checking)
        {
            return AdState.CheckingConsent;
        }
        if (AdConsentService.ConsentState == AdConsentService.ConsentCheckState.ProcessingForm)
        {
            return AdState.ProcessingConsentForm;
        }
        if (!AdConsentService.CanRequestAds)
        {
            return AdState.ConsentRequired;
        }
        return AdConsentService.SdkState == AdConsentService.SdkInitializationState.Failed
            ? AdState.InitializationFailed : AdState.Initializing;
    }

    /// <summary>실패 종류에 맞춰 동의·SDK 준비 또는 광고 로드만 다시 요청한다.</summary>
    public void RequestRetry()
    {
        if (_disposed || State == AdState.Showing)
        {
            return;
        }
        if (AdConsentService.TryRetryPreparation())
        {
            return;
        }
        if (State == AdState.Failed)
        {
            LoadRewardedAd();
        }
    }

    /// <summary>
    /// 광고를 중복 없이 요청하고 동기 예외가 발생하면 해당 요청을 무효화한 뒤 실패로 알린다.
    /// </summary>
    public void LoadRewardedAd()
    {
        if (_disposed || State == AdState.Showing)
        {
            return;
        }
        if (!AdConsentService.CanRequestAds || !AdConsentService.IsSdkInitialized)
        {
            HandleConsentChanged();
            return;
        }
        if (State == AdState.Loading)
        {
            return;
        }
        int version = ++_loadVersion;
        RewardedAd previous = _rewardedAd;
        _rewardedAd = null;
        DestroyAd(previous);
        try
        {
            SetState(AdState.Loading);
            RewardedAd.Load(_adUnitId, new AdRequest(), (ad, error) =>
                MobileAdsEventExecutor.ExecuteInUpdate(() => HandleAdLoaded(version, ad, error)));
        }
        catch (Exception exception)
        {
            _loadVersion++;
            SetState(AdState.Failed);
            Debug.LogWarning($"보상형 광고 Load 호출 예외: {exception.Message}");
        }
    }

    /// <summary>이전 요청의 결과는 폐기하고 현재 요청에서 받은 광고만 표시 대기 상태로 둔다.</summary>
    private void HandleAdLoaded(int version, RewardedAd ad, LoadAdError error)
    {
        if (_disposed || version != _loadVersion || !AdConsentService.CanRequestAds)
        {
            DestroyAd(ad);
            return;
        }
        if (error != null || ad == null)
        {
            DestroyAd(ad);
            Debug.LogWarning($"보상형 광고 로드 실패: {error}");
            SetState(AdState.Failed);
            return;
        }
        _rewardedAd = ad;
        _loadedAt = Time.realtimeSinceStartupAsDouble;
        SetState(AdState.Ready);
    }

    /// <summary>만료 광고는 다시 요청하고 유효한 광고의 보상과 종료를 구분한다. 표시 호출 예외는 즉시 실패로 처리한다.</summary>
    public bool TryShowRewardedAd(Action onRewardEarned, Action onClosed)
    {
        if (_disposed || !AdConsentService.CanRequestAds || State != AdState.Ready)
        {
            return false;
        }
        bool closed = false;
        bool showFailed = false;
        Action finish = () => MobileAdsEventExecutor.ExecuteInUpdate(HandleAdClosed);

        try
        {
            if (_rewardedAd == null || Time.realtimeSinceStartupAsDouble - _loadedAt >= AdLifetimeSeconds || !_rewardedAd.CanShowAd())
            {
                LoadRewardedAd();
                return false;
            }
            _rewardedAd.OnAdFullScreenContentClosed += finish;
            _rewardedAd.OnAdFullScreenContentFailed += error => finish();
            SetState(AdState.Showing);
            _rewardedAd.Show(reward => MobileAdsEventExecutor.ExecuteInUpdate(HandleRewardEarned));
            return true;
        }
        catch (Exception exception)
        {
            showFailed = true;
            closed = true;
            RewardedAd failedAd = _rewardedAd;
            _rewardedAd = null;
            DestroyAd(failedAd);
            SetState(AdState.Failed);
            Debug.LogWarning($"보상형 광고 Show 호출 예외: {exception.Message}");
            return false;
        }

        /// <summary>표시 호출이 실패하지 않았다면 종료 알림 뒤에 도착한 보상도 전달한다.</summary>
        void HandleRewardEarned()
        {
            if (!_disposed && !showFailed)
            {
                onRewardEarned?.Invoke();
            }
        }

        /// <summary>닫힘과 전체 화면 표시 실패를 한 번만 처리하고 종료를 알린 뒤 다음 광고를 요청한다.</summary>
        void HandleAdClosed()
        {
            if (_disposed || closed)
            {
                return;
            }
            closed = true;
            onClosed?.Invoke();
            SetState(AdState.Uninitialized);
            LoadRewardedAd();
        }
    }

    /// <summary>네이티브 광고 해제 실패가 상태 복구와 다음 광고 요청을 막지 않도록 처리한다.</summary>
    private static void DestroyAd(RewardedAd ad)
    {
        try
        {
            ad?.Destroy();
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"보상형 광고 해제 예외: {exception.Message}");
        }
    }

    /// <summary>
    /// 상태를 갱신하고 UI에 알린다.
    /// </summary>
    private void SetState(AdState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }

    /// <summary>
    /// 네이티브 광고 객체와 이벤트를 해제한다.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        AdConsentService.StateChanged -= HandleConsentChanged;
        _rewardedAd?.Destroy();
        _rewardedAd = null;
        StateChanged = null;
    }
}

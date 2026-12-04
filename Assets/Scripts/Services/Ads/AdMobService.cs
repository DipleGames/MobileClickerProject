using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using UnityEngine;

public sealed class AdMobService : IAdService
{
    private readonly string _adUnitId; // 플랫폼별 보상형 광고 단위 ID다.
    private RewardedAd _rewardedAd; // 한 번만 표시할 수 있는 광고 객체다.
    private bool _disposed; // 종료 후 도착한 SDK 콜백을 무시한다.
    public AdState State { get; private set; }
    public event Action<AdState> StateChanged; // 광고 상태 변경 알림이다.

    /// <summary>
    /// 표시할 보상형 광고 단위 ID를 지정한다.
    /// </summary>
    public AdMobService(string adUnitId)
    {
        _adUnitId = adUnitId;
    }

    /// <summary>
    /// AdMob SDK를 초기화하고 메인 스레드에서 첫 광고를 준비한다.
    /// </summary>
    public void Initialize()
    {
        SetState(AdState.Initializing);
        MobileAds.Initialize(status => MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            if (_disposed)
            {
                return;
            }
            if (status == null)
            {
                SetState(AdState.Failed);
                return;
            }
            LoadRewardedAd();
        }));
    }

    /// <summary>
    /// 사용한 광고를 정리하고 다음 광고를 비동기로 불러온다.
    /// </summary>
    public void LoadRewardedAd()
    {
        if (_disposed || State == AdState.Showing)
        {
            return;
        }
        _rewardedAd?.Destroy();
        _rewardedAd = null;
        SetState(AdState.Loading);
        RewardedAd.Load(_adUnitId, new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            if (_disposed)
            {
                ad?.Destroy();
                return;
            }
            if (error != null || ad == null)
            {
                ad?.Destroy();
                Debug.LogWarning($"보상형 광고 로드 실패: {error}");
                SetState(AdState.Failed);
                return;
            }
            _rewardedAd = ad;
            SetState(AdState.Ready);
        }));
    }

    /// <summary>
    /// 광고를 표시하며 SDK의 보상 획득 콜백에서만 보상을 전달한다.
    /// </summary>
    public bool TryShowRewardedAd(Action onRewardEarned, Action onClosed)
    {
        if (_disposed || State != AdState.Ready || _rewardedAd == null || !_rewardedAd.CanShowAd())
        {
            return false;
        }
        bool closed = false;
        Action finish = () => MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            if (_disposed || closed)
            {
                return;
            }
            closed = true;
            onClosed?.Invoke();
            SetState(AdState.Uninitialized);
            LoadRewardedAd();
        });
        _rewardedAd.OnAdFullScreenContentClosed += finish;
        _rewardedAd.OnAdFullScreenContentFailed += error => finish();
        SetState(AdState.Showing);
        _rewardedAd.Show(reward => MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            if (!_disposed)
            {
                onRewardEarned?.Invoke();
            }
        }));
        return true;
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
        _rewardedAd?.Destroy();
        _rewardedAd = null;
        StateChanged = null;
    }
}

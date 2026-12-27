using System;
using UnityEngine;

public class AdManager : SingleTon<AdManager>
{
    [SerializeField] private bool _useMockInEditor = true; // 에디터에서 SDK 없는 모의 시청을 사용한다.
    [SerializeField] private bool _mockGrantsReward = true; // 모의 광고의 보상 획득 결과다.
    [SerializeField] private string _androidRewardedAdUnitId = "ca-app-pub-3940256099942544/5224354917"; // Google 공식 Android 테스트 광고 ID다.
    [SerializeField] private string _iosRewardedAdUnitId = "ca-app-pub-3940256099942544/1712485313"; // Google 공식 iOS 테스트 광고 ID다.
    private IAdService _service; // SDK 구현을 추상화하는 광고 서비스다.
    private RewardedPlacement _placement; // 현재 씬에서 미리 로드한 광고의 보상 용도다.
    private bool _requestInProgress; // 동시에 여러 보상 요청을 받지 않는다.
    public AdState State => _service?.State ?? AdState.Uninitialized;
    public bool CanShowAd => !_requestInProgress && State == AdState.Ready;
    public bool CanRetryPreparation => !_requestInProgress && (_service is AdMobService adMob
        ? adMob.CanRetryPreparation : State == AdState.Failed);
    public event Action<AdState> OnAdStateChanged; // 패널이 광고 준비 상태를 표시한다.
    public event Action RewardGranted; // 보상 전달이 끝난 광고만 한 번 알린다.

    /// <summary>
    /// 씬에서 요청한 보상 용도와 실행 환경에 맞는 서비스를 한 번만 준비한다.
    /// </summary>
    internal void PrepareRewardedAd(RewardedPlacement placement)
    {
        if (_service != null)
        {
            return;
        }
        _placement = placement;
        if (Application.isEditor && _useMockInEditor)
        {
            _service = new MockAdService(this, _mockGrantsReward);
        }
        else
        {
            string adUnitId = Application.platform == RuntimePlatform.IPhonePlayer
                ? _iosRewardedAdUnitId
                : RewardedAdUnits.GetAndroidId(placement, _androidRewardedAdUnitId);
            _service = new AdMobService(adUnitId);
        }
        _service.StateChanged += HandleAdStateChanged;
        _service.Initialize();
    }

    /// <summary>
    /// 준비한 용도와 같은 요청에만 보상을 한 번 전달하고 거절·동기 예외 시 요청 잠금을 해제한다.
    /// </summary>
    internal bool TryShowRewardedAd(RewardedPlacement placement, Action onRewardEarned)
    {
        if (placement != _placement || !CanShowAd)
        {
            return false;
        }
        _requestInProgress = true;
        bool rewarded = false;
        bool accepted = false;
        try
        {
            accepted = _service.TryShowRewardedAd(() =>
            {
                if (rewarded)
                {
                    return;
                }
                rewarded = true;
                onRewardEarned?.Invoke();
                RewardGranted?.Invoke();
            }, () => _requestInProgress = false);
            return accepted;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"보상형 광고 요청 예외: {exception.Message}");
            return false;
        }
        finally
        {
            if (!accepted)
            {
                _requestInProgress = false;
            }
        }
    }

    /// <summary>
    /// 실패한 동의·SDK 준비 또는 광고 로드를 사용자 요청으로 다시 시도한다.
    /// </summary>
    public void RequestReload()
    {
        if (!CanRetryPreparation)
        {
            return;
        }
        if (_service is AdMobService adMob)
        {
            adMob.RequestRetry();
        }
        else
        {
            _service.LoadRewardedAd();
        }
    }

    /// <summary>
    /// 서비스 상태를 광고 사용 화면에 전달한다.
    /// </summary>
    private void HandleAdStateChanged(AdState state)
    {
        OnAdStateChanged?.Invoke(state);
    }

    /// <summary>
    /// 씬 종료 시 광고 상태 구독, 광고 서비스와 싱글톤 참조를 정리한다.
    /// </summary>
    protected override void OnDestroy()
    {
        if (_service != null)
        {
            _service.StateChanged -= HandleAdStateChanged;
            _service.Dispose();
        }
        base.OnDestroy();
    }
}

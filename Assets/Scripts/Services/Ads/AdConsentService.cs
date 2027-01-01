using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>앱 실행 단위의 UMP 확인과 광고 SDK 초기화를 관리한다.</summary>
public static class AdConsentService
{
    public enum ConsentCheckState
    {
        NotStarted,
        Checking,
        ProcessingForm,
        Completed
    }

    public enum SdkInitializationState
    {
        NotStarted,
        Initializing,
        Succeeded,
        Failed
    }
    private const int MaxInitializationAttempts = 3; // 최초 요청을 포함한 SDK 초기화 시도 상한이다.
    private const float RetryDelaySeconds = 5f; // 사용자 재시도의 최소 간격이다.
    private static int _initializationAttempts; // 이번 실행의 SDK 초기화 시도 횟수다.
    private static float _retryAvailableAt; // 실패 후 사용자 재시도를 허용할 실시간이다.
    private static bool _consentFailed; // 실패한 최초 동의 흐름만 다시 확인하도록 구분한다.
    private static bool _started; // 실행당 동의 정보 요청을 한 번으로 제한한다.
    private static bool _completed; // 최초 동의 확인 흐름이 종료됐는지 나타낸다.
    private static bool _busy; // 동의 폼 중복 표시와 광고 요청을 막는다.
    private static int _session; // 이전 실행에서 늦게 도착한 콜백을 무시한다.
    public static ConsentCheckState ConsentState { get; private set; }
    public static SdkInitializationState SdkState { get; private set; }
    public static bool IsSdkInitialized => SdkState == SdkInitializationState.Succeeded;
    public static bool IsPreparing => _busy || SdkState == SdkInitializationState.Initializing;
    public static bool CanRetryPreparation => !_busy && Time.realtimeSinceStartup >= _retryAvailableAt &&
        ((_consentFailed && !CanRequestAds) || (CanRequestAds && SdkState == SdkInitializationState.Failed &&
        _initializationAttempts < MaxInitializationAttempts));
    public static bool CanRequestAds => _completed && !_busy && ConsentInformation.CanRequestAds();
    public static bool IsPrivacyOptionsRequired => _completed && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
    public static bool CanShowPrivacyOptions => IsPrivacyOptionsRequired && !_busy;
    public static event Action StateChanged; // 동의와 SDK 준비 상태 변경을 알린다.

    /// <summary>도메인 재로드를 끈 에디터에서도 실행 단위 상태를 초기화한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        _session++;
        _started = false;
        _completed = false;
        _busy = false;
        _initializationAttempts = 0;
        _retryAvailableAt = 0f;
        _consentFailed = false;
        ConsentState = ConsentCheckState.NotStarted;
        SdkState = SdkInitializationState.NotStarted;
        StateChanged = null;
    }

    /// <summary>기기에서 첫 씬과 독립적으로 동의 확인을 시작한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeAtLaunch()
    {
        if (!Application.isEditor)
        {
            Initialize();
        }
    }

    /// <summary>로비 진입을 기다리게 하지 않고 실행당 한 번 UMP 정보를 갱신한다.</summary>
    public static void Initialize()
    {
        if (_started)
        {
            return;
        }
        _started = true;
        MobileAdsEventExecutor.Initialize();
        RequestConsentUpdate();
    }

    /// <summary>최초 실행과 재시도 때 동의 정보를 요청하고 같은 세션에서만 결과를 처리한다.</summary>
    private static void RequestConsentUpdate()
    {
        _busy = true;
        _completed = false;
        ConsentState = ConsentCheckState.Checking;
        StateChanged?.Invoke();
        int session = _session;
        try
        {
            ConsentInformation.Update(new ConsentRequestParameters(),
                error => Dispatch(session, () => HandleConsentUpdated(session, error)));
        }
        catch (Exception exception)
        {
            CompleteConsent(exception.Message);
        }
    }

    /// <summary>갱신 실패 시 동의 확인을 마치고 성공 시 SDK가 요구하는 동의 폼을 표시한다.</summary>
    private static void HandleConsentUpdated(int session, FormError error)
    {
        if (error != null)
        {
            CompleteConsent(error.Message);
            return;
        }

        try
        {
            ConsentState = ConsentCheckState.ProcessingForm;
            StateChanged?.Invoke();
            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                Dispatch(session, () => CompleteConsent(formError?.Message)));
        }
        catch (Exception exception)
        {
            CompleteConsent(exception.Message);
        }
    }

    /// <summary>오류가 발생해도 SDK에 남은 동의 상태로 광고 허용 여부를 재평가한다.</summary>
    private static void CompleteConsent(string error, bool isConsentUpdate = true)
    {
        _busy = false;
        _completed = true;
        ConsentState = ConsentCheckState.Completed;
        if (isConsentUpdate)
        {
            _consentFailed = !string.IsNullOrEmpty(error);
        }
        if (!string.IsNullOrEmpty(error))
        {
            Debug.LogWarning($"UMP 개인정보 동의 처리 실패: {error}");
            _retryAvailableAt = Time.realtimeSinceStartup + RetryDelaySeconds;
        }
        InitializeAdsIfAllowed();
        StateChanged?.Invoke();
    }

    /// <summary>광고 요청이 허용되면 현재 세션의 SDK 초기화를 시작하고 시도 횟수를 기록한다.</summary>
    private static void InitializeAdsIfAllowed()
    {
        if (!CanRequestAds || SdkState != SdkInitializationState.NotStarted)
        {
            return;
        }
        SdkState = SdkInitializationState.Initializing;
        _initializationAttempts++;
        StateChanged?.Invoke();
        int session = _session;
        try
        {
            MobileAds.Initialize(status => Dispatch(session, () => HandleSdkInitialized(status)));
        }
        catch (Exception exception)
        {
            HandleInitializationFailed(exception.Message);
        }
    }

    /// <summary>SDK 초기화 결과가 없으면 실패로 처리하고 결과가 있으면 광고를 준비할 수 있도록 알린다.</summary>
    private static void HandleSdkInitialized(InitializationStatus status)
    {
        if (status == null)
        {
            HandleInitializationFailed("AdMob SDK 초기화 결과가 없습니다.");
            return;
        }
        SdkState = SdkInitializationState.Succeeded;
        StateChanged?.Invoke();
    }

    /// <summary>SDK 초기화 실패를 알리고 제한된 사용자 재시도를 예약한다.</summary>
    private static void HandleInitializationFailed(string error)
    {
        SdkState = SdkInitializationState.Failed;
        _retryAvailableAt = Time.realtimeSinceStartup + RetryDelaySeconds;
        Debug.LogWarning($"AdMob SDK 초기화 실패 ({_initializationAttempts}/{MaxInitializationAttempts}): {error}");
        StateChanged?.Invoke();
    }

    /// <summary>실패한 동의 확인 또는 SDK 초기화만 사용자 요청으로 다시 시도한다.</summary>
    public static bool TryRetryPreparation()
    {
        if (!CanRetryPreparation)
        {
            return false;
        }
        if (_consentFailed && !CanRequestAds)
        {
            RequestConsentUpdate();
        }
        else
        {
            SdkState = SdkInitializationState.NotStarted;
            InitializeAdsIfAllowed();
        }
        return true;
    }

    /// <summary>필요한 사용자에게 개인정보 설정 폼을 표시하고 완료 후 권한을 다시 확인한다.</summary>
    public static void ShowPrivacyOptions()
    {
        if (!CanShowPrivacyOptions)
        {
            return;
        }
        _busy = true;
        ConsentState = ConsentCheckState.ProcessingForm;
        StateChanged?.Invoke();
        int session = _session;
        try
        {
            ConsentForm.ShowPrivacyOptionsForm(error => Dispatch(session, () => CompleteConsent(error?.Message, false)));
        }
        catch (Exception exception)
        {
            CompleteConsent(exception.Message, false);
        }
    }

    /// <summary>SDK 콜백을 현재 실행의 Unity 메인 스레드로 전달한다.</summary>
    private static void Dispatch(int session, Action action)
    {
        MobileAdsEventExecutor.ExecuteInUpdate(() =>
        {
            if (session == _session)
            {
                action();
            }
        });
    }
}

using System;
using System.Threading;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>앱 실행 단위의 UMP 확인과 광고 SDK 초기화를 관리한다.</summary>
public static class AdConsentService
{
    private static SynchronizationContext _context; // Unity 메인 스레드 실행 문맥이다.
    private static bool _started; // 실행당 동의 정보 요청을 한 번으로 제한한다.
    private static bool _completed; // 최초 동의 확인 흐름이 종료됐는지 나타낸다.
    private static bool _busy; // 동의 폼 중복 표시와 광고 요청을 막는다.
    private static bool _initializationStarted; // 앱 단위 SDK 중복 초기화를 막는다.
    private static int _session; // 이전 실행에서 늦게 도착한 콜백을 무시한다.
    public static bool IsSdkInitialized { get; private set; }
    public static bool CanRequestAds => _completed && !_busy && ConsentInformation.CanRequestAds();
    public static bool IsPrivacyOptionsRequired => _completed && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
    public static bool CanShowPrivacyOptions => IsPrivacyOptionsRequired && !_busy;
    public static event Action StateChanged; // 동의와 SDK 준비 상태 변경을 알린다.

    /// <summary>도메인 재로드를 끈 에디터에서도 실행 단위 상태를 초기화한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        _session++;
        _context = null;
        _started = false;
        _completed = false;
        _busy = false;
        _initializationStarted = false;
        IsSdkInitialized = false;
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
        _busy = true;
        _context = SynchronizationContext.Current;
        int session = _session;
        try
        {
            ConsentInformation.Update(new ConsentRequestParameters(), error => Dispatch(session, () =>
            {
                if (error != null)
                {
                    CompleteConsent(error.Message);
                    return;
                }
                try
                {
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError => Dispatch(session,
                        () => CompleteConsent(formError?.Message)));
                }
                catch (Exception exception)
                {
                    CompleteConsent(exception.Message);
                }
            }));
        }
        catch (Exception exception)
        {
            CompleteConsent(exception.Message);
        }
    }

    /// <summary>오류가 발생해도 SDK에 남은 동의 상태로 광고 허용 여부를 재평가한다.</summary>
    private static void CompleteConsent(string error)
    {
        _busy = false;
        _completed = true;
        if (!string.IsNullOrEmpty(error))
        {
            Debug.LogWarning($"UMP 개인정보 동의 처리 실패: {error}");
        }
        InitializeAdsIfAllowed();
        StateChanged?.Invoke();
    }

    /// <summary>동의가 허용된 경우에만 앱 단위 광고 SDK 초기화를 한 번 실행한다.</summary>
    private static void InitializeAdsIfAllowed()
    {
        if (!CanRequestAds || _initializationStarted)
        {
            return;
        }
        _initializationStarted = true;
        int session = _session;
        try
        {
            MobileAds.Initialize(status => Dispatch(session, () =>
            {
                IsSdkInitialized = status != null;
                if (!IsSdkInitialized)
                {
                    Debug.LogWarning("AdMob SDK 초기화 결과가 없습니다.");
                }
                StateChanged?.Invoke();
            }));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"AdMob SDK 초기화 실패: {exception.Message}");
        }
    }

    /// <summary>필요한 사용자에게 개인정보 설정 폼을 표시하고 완료 후 권한을 다시 확인한다.</summary>
    public static void ShowPrivacyOptions()
    {
        if (!CanShowPrivacyOptions)
        {
            return;
        }
        _busy = true;
        StateChanged?.Invoke();
        int session = _session;
        try
        {
            ConsentForm.ShowPrivacyOptionsForm(error => Dispatch(session, () => CompleteConsent(error?.Message)));
        }
        catch (Exception exception)
        {
            CompleteConsent(exception.Message);
        }
    }

    /// <summary>SDK 콜백을 현재 실행의 Unity 메인 스레드로 전달한다.</summary>
    private static void Dispatch(int session, Action action)
    {
        _context?.Post(_ =>
        {
            if (session == _session)
            {
                action();
            }
        }, null);
    }
}

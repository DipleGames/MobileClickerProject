using System.Collections.Generic;
using UnityEngine;

/// <summary>로비와 전투에서 같은 기기의 지원 주사율과 목표 프레임을 공유한다.</summary>
public static class FrameRateSettings
{
    private const string _preferenceKey = "TargetFrameRate"; // 게임 진행과 별개로 이 기기에 저장하는 FPS다.
    private static readonly HashSet<int> _refreshRates = new(); // 현재 해상도에서 사용할 수 있는 화면 주사율이다.

    public static int Current { get; private set; } // 실제 측정값이 아닌 사용자가 선택한 목표 FPS다.

    /// <summary>첫 씬 진입과 설정 창 열기 시 지원 모드를 읽고 저장된 목표 프레임을 복원한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Refresh()
    {
        _refreshRates.Clear();
#if UNITY_EDITOR
        // 에디터에서는 모니터 주사율과 관계없이 네 버튼의 표시 상태를 편집할 수 있다.
        _refreshRates.Add(90);
        _refreshRates.Add(120);
#elif UNITY_ANDROID
        try
        {
            ReadAndroidRefreshRates();
        }
        catch (AndroidJavaException exception)
        {
            Debug.LogWarning($"화면 주사율 조회 실패: {exception.Message}");
        }
#endif
        if (_refreshRates.Count == 0)
        {
            int rate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            _refreshRates.Add(rate > 0 ? rate : 60);
        }

        // 표준 모드가 보고되지 않으면 기존 모바일 기본값으로 요청한다.
        if (!IsSupported(30))
        {
            _refreshRates.Add(60);
        }

        int saved = PlayerPrefs.GetInt(_preferenceKey, 60);
        int fallback = IsSupported(60) ? 60 : 30;
        ApplyFrameRate(IsSupported(saved) ? saved : fallback);
    }

    /// <summary>지원 주사율 중 목표 FPS로 균등하게 나뉘는 모드가 있는지 확인한다.</summary>
    public static bool IsSupported(int fps)
    {
        if (fps != 30 && fps != 60 && fps != 90 && fps != 120)
        {
            return false;
        }

        foreach (int rate in _refreshRates)
        {
            if (rate > 0 && rate % fps == 0)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>지원하는 목표 FPS로 즉시 변경하고 다음 실행을 위해 기기에 저장한다.</summary>
    public static void SetFrameRate(int fps)
    {
        if (Current == fps || !IsSupported(fps))
        {
            return;
        }

        ApplyFrameRate(fps);
        PlayerPrefs.SetInt(_preferenceKey, fps);
        PlayerPrefs.Save();
    }

    /// <summary>선택값을 갱신하고 모바일에서만 렌더링 목표를 변경한다.</summary>
    private static void ApplyFrameRate(int fps)
    {
        Current = fps;
        if (Application.isMobilePlatform && Application.targetFrameRate != fps)
        {
            Application.targetFrameRate = fps;
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>다른 해상도에서만 지원하는 주사율을 제외하고 현재 디스플레이의 모드를 수집한다.</summary>
    private static void ReadAndroidRefreshRates()
    {
        AndroidJavaObject activity = UnityEngine.Android.AndroidApplication.currentActivity;
        using var manager = activity.Call<AndroidJavaObject>("getWindowManager");
        using var display = manager.Call<AndroidJavaObject>("getDefaultDisplay");
        using var current = display.Call<AndroidJavaObject>("getMode");
        int width = current.Call<int>("getPhysicalWidth");
        int height = current.Call<int>("getPhysicalHeight");

        foreach (AndroidJavaObject mode in display.Call<AndroidJavaObject[]>("getSupportedModes"))
        {
            using (mode)
            {
                if (mode.Call<int>("getPhysicalWidth") == width && mode.Call<int>("getPhysicalHeight") == height)
                {
                    _refreshRates.Add(Mathf.RoundToInt(mode.Call<float>("getRefreshRate")));
                }
            }
        }
    }
#endif
}

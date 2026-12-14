using UnityEngine;

public class HapticManager : SingleTon<HapticManager>
{
    [SerializeField] private bool _isEnabled = true;
    [SerializeField] private float _minInterval = 0.08f;

    private float _lastVibrationTime = float.NegativeInfinity;

#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject _vibrator;
    private AndroidJavaClass _vibrationEffect;
    private int _sdkVersion;
    private bool _hasVibrator;
    private bool _hasAmplitudeControl;
#endif

    public bool IsEnabled => _isEnabled;

    protected override void Awake()
    {
        base.Awake();

        if (Instance != this)
        {
            return;
        }

        DontDestroyOnLoad(gameObject);

        _isEnabled = PlayerPrefs.GetInt("HapticEnabled", 1) == 1;

        Initialize();
    }

    private void Initialize()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        using var version = new AndroidJavaClass("android.os.Build$VERSION");

        _sdkVersion = version.GetStatic<int>("SDK_INT");
        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

        if (_vibrator == null)
        {
            return;
        }

        _hasVibrator = _vibrator.Call<bool>("hasVibrator");

        if (_sdkVersion >= 26 && _hasVibrator)
        {
            _vibrationEffect = new AndroidJavaClass("android.os.VibrationEffect");
            _hasAmplitudeControl = _vibrator.Call<bool>("hasAmplitudeControl");
        }
#endif
    }

    public void Vibrate(long duration, int amplitude, bool ignoreInterval = false)
    {
        if (!_isEnabled || duration <= 0)
        {
            return;
        }

        if (!ignoreInterval && Time.unscaledTime - _lastVibrationTime < _minInterval)
        {
            return;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        if (_vibrator == null || !_hasVibrator)
        {
            return;
        }

        amplitude = Mathf.Clamp(amplitude, 1, 255);

        if (_sdkVersion >= 26)
        {
            if (!_hasAmplitudeControl)
            {
                amplitude = -1;
            }

            using var effect = _vibrationEffect.CallStatic<AndroidJavaObject>("createOneShot", duration, amplitude);
            _vibrator.Call("vibrate", effect);
        }
        else
        {
            _vibrator.Call("vibrate", duration);
        }

        _lastVibrationTime = Time.unscaledTime;
#endif
    }

    public void SetEnabled(bool isEnabled)
    {
        _isEnabled = isEnabled;

        PlayerPrefs.SetInt("HapticEnabled", isEnabled ? 1 : 0);
        PlayerPrefs.Save();

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!isEnabled)
        {
            _vibrator?.Call("cancel");
        }
#endif
    }

    /// <summary>진동 리소스와 싱글톤 참조를 정리한다.</summary>
    protected override void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        _vibrator?.Call("cancel");
        _vibrator?.Dispose();
        _vibrationEffect?.Dispose();
#endif
        base.OnDestroy();
    }
}

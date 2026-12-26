using System;
using System.Globalization;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.RemoteConfig;
using UnityEngine;

/// <summary>Unity 원격 설정을 조회한다. 게임의 Google Play 로그인 및 프로필 선택과 독립적으로 동작한다.</summary>
public static class RemoteConfigManager
{
    private static Task<RuntimeConfig> _pendingFetch; // 여러 기능이 동시에 조회하면 진행 중인 요청을 공유한다.

    internal static event Action<DateTimeOffset> ServerTimeReceived; // 온라인 조회에 성공한 응답의 UTC 시각만 전달한다.

    /// <summary>모든 이용자에게 같은 설정을 요청할 때 사용하는 빈 특성이다.</summary>
    private struct EmptyAttributes
    {
    }

    /// <summary>에디터에서 도메인 재로드를 끈 경우에도 이전 플레이의 요청과 응답 구독을 재사용하지 않는다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPendingFetch()
    {
        _pendingFetch = null;
        ServerTimeReceived = null;
    }

    /// <summary>원격 응답 또는 SDK가 돌려준 캐시에서 JSON을 읽고 조회할 수 없으면 기본 설정을 쓰도록 null을 반환한다.</summary>
    public static async Task<string> FetchJsonAsync(string key)
    {
        RuntimeConfig settings = await FetchConfigAsync();
        if (settings == null)
        {
            return null;
        }
        bool hasKey = settings.HasKey(key);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log($"Remote Config {key} ({settings.origin}) · {(hasKey ? "설정 있음" : "기본값 사용")}");
#endif
        return hasKey ? settings.GetJson(key) : null;
    }

    /// <summary>한 온라인 응답에서 여러 키를 읽는다. 미등록 키와 구분하도록 조회 실패나 캐시 응답은 배열 자체를 반환하지 않는다.</summary>
    internal static async Task<string[]> FetchLiveJsonAsync(params string[] keys)
    {
        RuntimeConfig settings = await FetchConfigAsync();
        if (settings == null || settings.origin != ConfigOrigin.Remote ||
            RemoteConfigService.Instance.requestStatus != ConfigRequestStatus.Success)
        {
            return null;
        }

        var values = new string[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            values[i] = settings.HasKey(keys[i]) ? settings.GetJson(keys[i]) : null;
        }
        return values;
    }

    /// <summary>새 날짜 확인과 재연결에서도 출석·소식과 동일한 원격 조회를 공유한다.</summary>
    internal static void RequestServerTime()
    {
        _ = FetchConfigAsync();
    }

    /// <summary>로비 기능들이 진행 중인 조회만 공유하고 이후 다시 요청하면 새 설정을 가져온다.</summary>
    private static async Task<RuntimeConfig> FetchConfigAsync()
    {
        if (Application.internetReachability == NetworkReachability.NotReachable || string.IsNullOrEmpty(Application.cloudProjectId))
        {
            return null;
        }

        try
        {
            if (_pendingFetch == null || _pendingFetch.IsCompleted)
            {
                _pendingFetch = FetchSettingsAsync();
            }

            return await _pendingFetch;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"원격 설정 조회 실패 ({exception.GetType().Name})");
            return null;
        }
    }

    /// <summary>Unity 서비스 초기화와 익명 인증을 마친 뒤 실제 조회 동안만 응답 헤더를 수신한다.</summary>
    private static async Task<RuntimeConfig> FetchSettingsAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        var service = RemoteConfigService.Instance;
        service.FetchCompleted += HandleFetchCompleted;
        try
        {
            return await service.FetchConfigsAsync(new EmptyAttributes(), new EmptyAttributes());
        }
        finally
        {
            service.FetchCompleted -= HandleFetchCompleted;
        }
    }

    /// <summary>캐시와 실패 응답을 제외하고 실제 응답의 HTTP Date를 표준 UTC 시각으로 읽는다.</summary>
    private static void HandleFetchCompleted(ConfigResponse response)
    {
        if (response.requestOrigin != ConfigOrigin.Remote || response.status != ConfigRequestStatus.Success ||
            response.headers == null)
        {
            return;
        }

        foreach (var header in response.headers)
        {
            if (string.Equals(header.Key, "Date", StringComparison.OrdinalIgnoreCase) &&
                DateTimeOffset.TryParseExact(header.Value, "r", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset utc))
            {
                ServerTimeReceived?.Invoke(utc);
                return;
            }
        }
    }
}

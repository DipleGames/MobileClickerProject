using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>에디터의 로컬 게스트와 Android의 실제 계정 경계를 한 곳에서 결정한다.</summary>
internal static class ShopAccount
{
    /// <summary>에디터는 로컬 호스트만, Android는 웹 클라이언트 ID와 HTTPS 주소를 모두 설정한 경우만 허용한다.</summary>
    internal static string GetServerAddress(string address)
    {
#if UNITY_EDITOR
        return EditorShopGuest.Enabled ? EditorShopServer.Address : null;
#elif UNITY_ANDROID && GOOGLE_PLAY_GAMES
        if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
            string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment))
        {
            var settings = GooglePlayGames.PlayGamesSettings.LoadInstance();
            return settings != null && !string.IsNullOrWhiteSpace(settings.WebClientId) ? address : null;
        }
        return null;
#else
        return null;
#endif
    }

    /// <summary>에디터의 별도 게스트 또는 인증과 저장 선택이 일치하는 Google 계정만 돌려준다.</summary>
    internal static string GetPlayerId()
    {
        SaveManager saves = SaveManager.Instance;
        if (saves == null)
        {
            return null;
        }
#if UNITY_EDITOR
        return EditorShopGuest.Enabled && string.IsNullOrEmpty(saves.PlayerId) ? "editor-guest" : null;
#elif UNITY_ANDROID && GOOGLE_PLAY_GAMES
        var google = GooglePlayManager.Instance;
        string playerId = google != null && google.IsAuthenticated ? google.GetAuthenticatedPlayerId() : null;
        return !string.IsNullOrEmpty(playerId) && playerId == saves.PlayerId ? playerId : null;
#else
        return null;
#endif
    }

    /// <summary>실제 기기에서는 Play Games가 발급한 일회용 서버 인증 코드만 보낸다.</summary>
    internal static async Task<string> RequestCodeAsync()
    {
#if UNITY_EDITOR
        return await Task.FromResult(GetPlayerId());
#elif UNITY_ANDROID && GOOGLE_PLAY_GAMES
        var settings = GooglePlayGames.PlayGamesSettings.LoadInstance();
        if (settings == null || string.IsNullOrWhiteSpace(settings.WebClientId))
        {
            throw new InvalidOperationException("Play Games 웹 클라이언트 ID를 설정해 주세요.");
        }

        var response = new TaskCompletionSource<string>();
        GooglePlayGames.PlayGamesPlatform.Instance.RequestServerSideAccess(false, code => response.TrySetResult(code));
        if (await Task.WhenAny(response.Task, Task.Delay(15000)) != response.Task ||
            string.IsNullOrWhiteSpace(response.Task.Result))
        {
            throw new InvalidOperationException("Play Games 인증 코드를 받지 못했습니다.");
        }
        return await response.Task;
#else
        return await Task.FromResult<string>(null);
#endif
    }
}

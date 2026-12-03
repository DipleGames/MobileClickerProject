using System;
using UnityEngine;
#if GOOGLE_PLAY_GAMES
using GooglePlayGames;
#endif

/// <summary>
/// Google Play Games 리더보드 점수 제출과 표시를 담당한다.
/// </summary>
public class LeaderboardService
{
    private readonly string _leaderboardId; // Play Console에서 생성한 리더보드 ID
    private readonly Func<bool> _isAuthenticated; // GPGS 인증 상태 조회 함수
    private bool HasLeaderboardId => !string.IsNullOrEmpty(_leaderboardId) && !_leaderboardId.StartsWith("REPLACE_", StringComparison.Ordinal);

    /// <summary>
    /// 리더보드 ID와 인증 상태 확인 함수를 지정해 서비스를 만든다.
    /// </summary>
    public LeaderboardService(string leaderboardId, Func<bool> isAuthenticated)
    {
        _leaderboardId = leaderboardId;
        _isAuthenticated = isAuthenticated;
    }

    /// <summary>
    /// 현재 인증 상태에서 리더보드 점수를 제출한다.
    /// </summary>
    public void SubmitScore(long score, Action<bool> onComplete = null)
    {
        if (!_isAuthenticated() || !HasLeaderboardId)
        {
            onComplete?.Invoke(false);
            return;
        }

#if GOOGLE_PLAY_GAMES
        PlayGamesPlatform.Instance.ReportScore(score, _leaderboardId, success => onComplete?.Invoke(success));
#else
        onComplete?.Invoke(false);
#endif
    }

    /// <summary>
    /// 지정된 리더보드의 Google Play Games 기본 화면을 연다.
    /// </summary>
    public void ShowLeaderboard()
    {
        if (!_isAuthenticated() || !HasLeaderboardId)
        {
            Debug.LogWarning("리더보드를 열 수 없습니다. GPGS 인증과 리더보드 ID 설정을 확인하세요.");
            return;
        }

#if GOOGLE_PLAY_GAMES
        PlayGamesPlatform.Instance.ShowLeaderboardUI(_leaderboardId);
#endif
    }
}

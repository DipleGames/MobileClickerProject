using System;
using System.Collections;
using UnityEngine;

public sealed class MockAdService : IAdService
{
    private readonly MonoBehaviour _host; // 코루틴 실행 호스트다.
    private readonly bool _grantReward; // 테스트 보상 획득 여부다.
    private Coroutine _showRoutine; // 진행 중인 모의 광고다.
    public AdState State { get; private set; }
    public event Action<AdState> StateChanged; // 광고 상태 변경 알림이다.

    /// <summary>
    /// 모의 시청 호스트와 결과를 지정한다.
    /// </summary>
    public MockAdService(MonoBehaviour host, bool grantReward)
    {
        _host = host;
        _grantReward = grantReward;
    }

    /// <summary>
    /// 초기화를 마치고 광고를 준비한다.
    /// </summary>
    public void Initialize()
    {
        SetState(AdState.Initializing);
        LoadRewardedAd();
    }

    /// <summary>
    /// 모의 광고를 준비 상태로 만든다.
    /// </summary>
    public void LoadRewardedAd()
    {
        SetState(AdState.Loading);
        SetState(AdState.Ready);
    }

    /// <summary>
    /// 준비된 모의 광고를 한 번 실행한다.
    /// </summary>
    public bool TryShowRewardedAd(Action onRewardEarned, Action onClosed)
    {
        if (State != AdState.Ready)
        {
            return false;
        }
        SetState(AdState.Showing);
        _showRoutine = _host.StartCoroutine(ShowRewardedAdRoutine(onRewardEarned, onClosed));
        return true;
    }

    /// <summary>
    /// 시청 시간을 흉내 내고 보상 결과와 종료를 순서대로 전달한다.
    /// </summary>
    private IEnumerator ShowRewardedAdRoutine(Action onRewardEarned, Action onClosed)
    {
        yield return new WaitForSecondsRealtime(1f);
        if (_grantReward)
        {
            onRewardEarned?.Invoke();
        }
        _showRoutine = null;
        onClosed?.Invoke();
        LoadRewardedAd();
    }

    /// <summary>
    /// 상태를 갱신하고 알린다.
    /// </summary>
    private void SetState(AdState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }

    /// <summary>
    /// 진행 중인 모의 시청과 콜백을 해제한다.
    /// </summary>
    public void Dispose()
    {
        if (_showRoutine != null && _host != null)
        {
            _host.StopCoroutine(_showRoutine);
        }
        StateChanged = null;
    }
}

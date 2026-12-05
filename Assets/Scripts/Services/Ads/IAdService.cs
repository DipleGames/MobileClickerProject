using System;

public interface IAdService : IDisposable
{
    AdState State { get; }
    event Action<AdState> StateChanged;
    /// <summary>
    /// SDK를 초기화하고 첫 광고를 준비한다.
    /// </summary>
    void Initialize();
    /// <summary>
    /// 다음 보상형 광고를 불러온다.
    /// </summary>
    void LoadRewardedAd();
    /// <summary>
    /// 광고를 표시하고 보상 획득과 종료를 별도로 알린다.
    /// </summary>
    bool TryShowRewardedAd(Action onRewardEarned, Action onClosed);
}

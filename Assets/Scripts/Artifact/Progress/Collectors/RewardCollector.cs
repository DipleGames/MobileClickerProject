using System;

/// <summary>실제 지급된 광고 보상과 골드 드롭 이벤트를 수집한다.</summary>
internal sealed class RewardCollector : IArtifactCollector
{
    private Action<ArtifactEvent> _record; // 진행 기록을 한 곳에서 갱신하는 콜백이다.
    private AdManager _adManager; // 시청 보상이 지급된 광고만 집계한다.
    private DropManager _drops; // 실제 골드 드롭 성공을 전달한다.

    /// <summary>실제 지급된 광고 보상과 골드 드롭 이벤트를 연결한다.</summary>
    public void Subscribe(Action<ArtifactEvent> record)
    {
        _record = record;
        _adManager = AdManager.Instance;
        _drops = DropManager.Instance;

        if (_adManager != null)
        {
            _adManager.RewardGranted += AddAdWatchCount;
        }
        _drops.OnGoldDropped += AddGoldDrop;
    }

    /// <summary>구독 당시의 대상에서 이벤트를 해제한다.</summary>
    public void Unsubscribe()
    {
        if (_adManager != null)
        {
            _adManager.RewardGranted -= AddAdWatchCount;
        }
        if (_drops != null)
        {
            _drops.OnGoldDropped -= AddGoldDrop;
        }
    }

    /// <summary>보상이 지급된 광고만 전달한다.</summary>
    private void AddAdWatchCount()
    {
        _record(new ArtifactEvent(ArtifactConditionType.AdWatchCount));
    }

    /// <summary>정산 금액과 무관하게 골드가 드롭된 횟수만 기록한다.</summary>
    private void AddGoldDrop()
    {
        _record(new ArtifactEvent(ArtifactConditionType.GoldDropped));
    }
}

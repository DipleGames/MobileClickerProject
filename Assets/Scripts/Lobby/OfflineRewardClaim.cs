using System;
using BreakInfinity;

/// <summary>로비 접속 한 번의 기본 지급과 같은 금액의 광고 추가 지급을 같은 저장본에만 허용한다.</summary>
internal sealed class OfflineRewardClaim
{
    private readonly long _revision; // 보상을 계산할 때 선택된 진행 번호다.
    private readonly string _previousTime; // 이미 정산한 저장을 다시 적용하지 않기 위한 기준 시각이다.
    private readonly long _deferredStart; // 같은 진행 번호라도 미정산 기준이 바뀌었으면 지급을 취소한다.
    private readonly string _settledTime; // 기본 보상과 함께 기록할 접속 시각이다.
    private readonly BigDouble _gold; // 광고를 볼 때 재계산하지 않고 추가 지급할 금액이다.

    /// <summary>저장본과 미정산 기준, 확인된 접속 시각에 해당하는 지급 조건을 고정한다.</summary>
    internal OfflineRewardClaim(SaveData data, DateTimeOffset enteredAt, BigDouble gold)
    {
        _revision = data.saveRevision;
        _previousTime = data.lastSaveTime;
        _deferredStart = data.deferredRewardStartUtcTicks;
        _settledTime = enteredAt.UtcDateTime.ToString("O");
        _gold = gold;
    }

    /// <summary>정산 직전에 기준을 대조하고 골드 지급과 보류 해제, 다음 기준 시각을 함께 기록한다.</summary>
    internal bool TryApplyReward(SaveData data)
    {
        if (data.saveRevision != _revision || data.lastSaveTime != _previousTime ||
            data.deferredRewardStartUtcTicks != _deferredStart || !TryAddGold(data))
        {
            return false;
        }
        data.deferredRewardStartUtcTicks = 0;
        data.lastSaveTime = _settledTime;
        return true;
    }

    /// <summary>기본 지급 직후의 저장에만 광고 골드와 유물의 보상 광고 시청 횟수를 함께 기록한다.</summary>
    internal bool TryApplyBonus(SaveData data)
    {
        if (data.saveRevision != _revision + 1 || data.lastSaveTime != _settledTime || !TryAddGold(data))
        {
            return false;
        }
        data.artifactProgressData ??= new ArtifactProgressData();
        if (data.artifactProgressData.totalAdWatchCount < int.MaxValue)
        {
            data.artifactProgressData.totalAdWatchCount++;
        }
        return true;
    }

    /// <summary>표현 가능한 양수 증가분만 저장 잔액에 더한다.</summary>
    private bool TryAddGold(SaveData data)
    {
        BigDouble total = data.Gold + _gold;
        if (_gold <= 0 || total <= data.Gold || BigDouble.IsNaN(total) || BigDouble.IsInfinity(total))
        {
            return false;
        }
        data.SetGold(total);
        return true;
    }
}

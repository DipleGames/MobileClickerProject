using System;
using UnityEngine;

public class DropManager : SingleTon<DropManager>
{
    private double _pendingGold; // 몬스터 처치 시 정산할 골드다.
    private float _buffGoldMultiplier = 1f; // 골드 획득량 축복 배율이다.
    private double _artifactGoldMultiplier = 1; // 골드 획득량 유물 배율이다.

    public double PendingGold => _pendingGold;
    public event Action OnGoldDropped; // 코인 연출에 드롭을 알린다.

    /// <summary>유물로 증가한 골드 획득 배율을 적용한다.</summary>
    public void SetArtifactGoldMultiplier(double multiplier)
    {
        _artifactGoldMultiplier = multiplier;
    }

    /// <summary>골드 획득량 축복 배율을 적용한다.</summary>
    public void SetBuffGoldMultiplier(float multiplier)
    {
        _buffGoldMultiplier = multiplier;
    }

    /// <summary>유효한 탭마다 드롭을 한 번 판정하고 장시간 훈련해도 정산액이 유한하도록 누적한다.</summary>
    public void DropGold(double damage)
    {
        if (damage <= 0 || double.IsNaN(damage) || double.IsInfinity(damage))
        {
            return;
        }

        double chance = StatManager.Instance.Player.DropChance.CurrentValue;
        if (UnityEngine.Random.value < chance / 100)
        {
            double amount = damage * _buffGoldMultiplier * _artifactGoldMultiplier;
            _pendingGold = Math.Min(double.MaxValue, _pendingGold + amount);
            OnGoldDropped?.Invoke();
        }
    }

    /// <summary>누적 골드를 반환하고 다음 몬스터의 누적액을 초기화한다.</summary>
    public double CollectPendingGold()
    {
        double gold = _pendingGold;
        _pendingGold = 0;
        return gold;
    }
}

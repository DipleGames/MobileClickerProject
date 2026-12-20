using BreakInfinity;
using System;
using UnityEngine;

public class DropManager : SingleTon<DropManager>
{
    private BigDouble _pendingGold; // 몬스터 처치 시 정산할 골드다.
    private float _buffGoldMultiplier = 1f; // 골드 획득량 축복 배율이다.
    private double _artifactGoldMultiplier = 1; // 골드 획득량 유물 배율이다.

    public BigDouble PendingGold => _pendingGold;
    public event Action OnGoldDropped; // 코인 연출에 드롭을 알린다.
    public event Action<BigDouble> OnGoldSettled; // 지갑에 지급한 금액을 획득 연출에 전달한다.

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

    /// <summary>드롭에 성공하면 최고 도달 스테이지의 골드에 축복과 유물 배율을 적용해 쌓는다.</summary>
    public void DropGold(PlayerStats player, int highestStage)
    {
        double chance = player.DropChance.CurrentValue.ToDouble();
        if (UnityEngine.Random.value >= chance / 100)
        {
            return;
        }

        BigDouble baseGold = player.GoldScaling.CalculateGold(highestStage);
        BigDouble amount = baseGold * _buffGoldMultiplier * _artifactGoldMultiplier;
        if (amount <= 0 || BigDouble.IsNaN(amount) || BigDouble.IsInfinity(amount))
        {
            return;
        }

        _pendingGold += amount;
        OnGoldDropped?.Invoke();
    }

    /// <summary>다음 적에게 골드가 이월되지 않도록 먼저 누적액을 비우고 실제 지급이 끝나면 알린다.</summary>
    public void SettleGold()
    {
        BigDouble amount = _pendingGold;
        _pendingGold = 0d;
        if (amount <= 0d)
        {
            return;
        }

        GoldManager.Instance.AddGold(amount);
        OnGoldSettled?.Invoke(amount);
    }
}

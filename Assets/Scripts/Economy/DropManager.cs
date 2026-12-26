using BreakInfinity;
using System;
using UnityEngine;

/// <summary>골드 지급 후 획득 연출을 재생할지 기존 연출까지 정리할지 결정한다.</summary>
public enum GoldSettlementMode
{
    Normal,
    Silent
}

public class DropManager : SingleTon<DropManager>
{
    private BigDouble _pendingGold; // 몬스터 처치 시 정산할 골드다.
    private float _buffGoldMultiplier = 1f; // 골드 획득량 축복 배율이다.
    private double _artifactGoldMultiplier = 1; // 골드 획득량 유물 배율이다.

    public BigDouble PendingGold => _pendingGold;
    public event Action OnGoldDropped; // 코인 연출에 드롭을 알린다.
    public event Action<BigDouble, GoldSettlementMode> OnGoldSettled; // 지급액과 연출 방식을 알리며 무연출 정산은 잔액이 없어도 전달한다.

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

    /// <summary>드롭에 성공하면 축복과 유물을 반영하고 샌드백 훈련 배율까지 적용한 골드를 누적한다.</summary>
    public void DropGold(PlayerStats player, int highestStage, bool isTraining)
    {
        double chance = player.DropChance.CurrentValue.ToDouble();
        if (UnityEngine.Random.value >= chance / 100)
        {
            return;
        }

        StageGoldScaling scaling = player.GoldScaling;
        BigDouble gold = scaling.CalculateGold(highestStage) * _buffGoldMultiplier * _artifactGoldMultiplier;
        BigDouble amount = scaling.ApplyTrainingMultiplier(gold, isTraining);
        if (amount <= 0 || BigDouble.IsNaN(amount) || BigDouble.IsInfinity(amount))
        {
            return;
        }

        _pendingGold += amount;
        OnGoldDropped?.Invoke();
    }

    /// <summary>누적액을 먼저 비우고 한 번만 지급한다. 무연출 정산은 이전 정산의 잔여 연출도 정리한다.</summary>
    public void SettleGold(GoldSettlementMode mode = GoldSettlementMode.Normal)
    {
        BigDouble amount = _pendingGold;
        _pendingGold = 0d;
        if (amount > 0d)
        {
            GoldManager.Instance.AddGold(amount);
        }

        if (amount > 0d || mode == GoldSettlementMode.Silent)
        {
            OnGoldSettled?.Invoke(amount, mode);
        }
    }
}

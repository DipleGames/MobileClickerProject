using BreakInfinity;

/// <summary>보유 골드와 이번 접속의 최고 보유량을 관리한다.</summary>
public class GoldManager : SingleTon<GoldManager>
{
    public event System.Action OnGoldChanged; // 지급이나 결제로 보유 골드가 바뀌면 알린다.

    private BigDouble _offlineBonus; // 이번 복귀에서 광고 시청으로 한 번 더 받을 수 있는 금액이다.

    public BigDouble CurrentGold { get; private set; }
    public BigDouble HighestGold { get; private set; }

    /// <summary>보유 골드와 이번 접속의 최고 보유량을 갱신한 뒤 변경을 알린다.</summary>
    private void SetGold(BigDouble amount)
    {
        CurrentGold = amount;
        HighestGold = BigDouble.Max(HighestGold, amount);
        OnGoldChanged?.Invoke();
    }

    /// <summary>정산한 골드를 보유 잔액에 더한다.</summary>
    public void AddGold(BigDouble amount)
    {
        SetGold(CurrentGold + amount);
    }

    /// <summary>유효한 비용을 지불할 수 있을 때만 잔액에서 차감한다.</summary>
    public bool TrySubtractGold(BigDouble amount)
    {
        if (amount < 0 || BigDouble.IsNaN(amount) || BigDouble.IsInfinity(amount) || CurrentGold < amount)
        {
            return false;
        }

        SetGold(CurrentGold - amount);
        return true;
    }

    /// <summary>저장 잔액과 기본 복귀 보상을 한 번에 반영하고 광고 추가 지급액을 고정한다.</summary>
    public void RestoreGold(BigDouble savedGold, BigDouble offlineReward)
    {
        _offlineBonus = offlineReward;
        SetGold(savedGold + offlineReward);
    }

    /// <summary>광고 보상 콜백에서 기본 복귀 보상과 같은 금액을 한 번만 더하고 저장을 요청한다.</summary>
    public bool TryClaimOfflineBonus(out BigDouble bonus)
    {
        bonus = _offlineBonus;
        if (bonus <= 0 || BigDouble.IsInfinity(CurrentGold + bonus))
        {
            return false;
        }

        _offlineBonus = 0;
        AddGold(bonus);
        SaveDataChanges.Notify();
        return true;
    }
}

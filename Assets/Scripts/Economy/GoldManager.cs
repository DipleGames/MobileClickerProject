using BreakInfinity;

/// <summary>보유 골드와 이번 접속의 최고 보유량을 관리한다.</summary>
public class GoldManager : SingleTon<GoldManager>
{
    public event System.Action OnGoldChanged; // 지급이나 결제로 보유 골드가 바뀌면 알린다.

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

    /// <summary>로비에서 정산한 저장 잔액을 전투의 보유량과 최고 보유량에 반영한다.</summary>
    public void RestoreGold(BigDouble savedGold)
    {
        SetGold(savedGold);
    }
}

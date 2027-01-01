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

    /// <summary>실패 사유를 사용하지 않는 구매와 재련에도 같은 차감 조건을 적용한다.</summary>
    public bool TrySubtractGold(BigDouble amount)
    {
        return TrySubtractGold(amount, out _);
    }

    /// <summary>유효한 금액만 결제하고 강화 실패음을 위해 잔액 부족을 잘못된 가격과 구분한다.</summary>
    public bool TrySubtractGold(BigDouble amount, out bool insufficientGold)
    {
        insufficientGold = false;
        if (amount < 0 || BigDouble.IsNaN(amount) || BigDouble.IsInfinity(amount))
        {
            return false;
        }
        if (CurrentGold < amount)
        {
            insufficientGold = true;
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

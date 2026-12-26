using BreakInfinity;

public interface IUpgradeable
{
    bool CanUpgrade { get; }

    /// <summary>선택한 강화 방식에 따라 한 단계의 가격 또는 일괄 구매 수량과 총액을 구한다.</summary>
    (int Levels, BigDouble Cost) GetUpgradeQuote(StatUpgradeMode mode, BigDouble gold);

    /// <summary>결제가 끝난 단계 수를 한 번에 반영한다.</summary>
    void Upgrade(int levels);
}

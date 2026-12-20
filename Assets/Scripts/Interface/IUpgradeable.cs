using BreakInfinity;

public interface IUpgradeable
{
    bool CanUpgrade { get; }
    BigDouble UpgradeCost { get; }

    /// <summary>결제가 끝난 대상의 레벨을 한 단계 올린다.</summary>
    void Upgrade();
}

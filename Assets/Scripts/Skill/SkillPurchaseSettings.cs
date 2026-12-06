using System;

[Serializable]
public class SkillPurchaseSettings
{
    public double requiredGold; // 스킬 구매에 필요한 골드다.

    /// <summary>
    /// 구매 가격이 유효하고 보유 골드가 충분한지 확인한다.
    /// </summary>
    public bool CanPurchase(double currentGold)
    {
        return !double.IsNaN(requiredGold) && !double.IsInfinity(requiredGold) && requiredGold >= 0d && currentGold >= requiredGold;
    }
}

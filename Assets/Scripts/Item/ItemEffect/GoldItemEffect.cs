using BreakInfinity;
using UnityEngine;

/// <summary>인벤토리에 보관한 소비 아이템을 사용할 때 설정한 고정 골드를 지급한다.</summary>
[CreateAssetMenu(menuName = "Item/Effects/Gold")]
public sealed class GoldItemEffect : ItemEffect, IConsumableEffect
{
    [SerializeField, Min(1)] private int _amount = 1; // 한 개를 사용할 때 더할 골드다.

    /// <summary>소비 요청 시 잔액에 반영할 수 있는 금액만 지급한다.</summary>
    public bool TryApply()
    {
        GoldManager wallet = GoldManager.Instance;
        if (wallet == null || _amount <= 0)
        {
            return false;
        }

        BigDouble total = wallet.CurrentGold + _amount;
        if (BigDouble.IsInfinity(total) || !(total > wallet.CurrentGold))
        {
            return false;
        }

        wallet.AddGold(_amount);
        return true;
    }
}

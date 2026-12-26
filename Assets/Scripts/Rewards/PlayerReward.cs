using System;
using UnityEngine;

public enum PlayerRewardType
{
    [InspectorName("아이템")] Item = 0,
    [InspectorName("골드")] Gold = 1
}

[Serializable]
public struct PlayerReward
{
    [SerializeField] private PlayerRewardType _type; // 보관할 아이템 또는 즉시 지급할 골드를 고른다.
    [SerializeField] private ItemConfig _item; // 아이템 보상일 때 표시하고 지급할 정의다.
    [SerializeField, Min(1)] private int _amount; // 한 번에 지급할 수량이다.

    public PlayerRewardType Type => _type;
    public ItemConfig Item => _item;
    public int Amount => _amount;

    /// <summary>출석·우편·던전이 공유하는 보상의 종류와 수량을 지정한다.</summary>
    internal PlayerReward(PlayerRewardType type, ItemConfig item, int amount)
    {
        _type = type;
        _item = item;
        _amount = amount;
    }

    /// <summary>아이템 이름과 보유 단위 또는 골드 금액을 보상 화면에 맞게 표시한다.</summary>
    public string GetLabel()
    {
        if (_type == PlayerRewardType.Gold)
        {
            return $"{_amount:N0} 골드";
        }
        return _item != null ? $"{_item.DisplayName} {_amount:N0}개" : "보상 미설정";
    }
}

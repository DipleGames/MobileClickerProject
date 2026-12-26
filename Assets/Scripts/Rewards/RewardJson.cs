using Newtonsoft.Json.Linq;

/// <summary>출석과 우편에서 공통으로 사용하는 보상 JSON과 양의 정수 필드를 검사한다.</summary>
internal static class RewardJson
{
    /// <summary>등록된 아이템과 수량 또는 즉시 지급 골드 중 한 종류만 허용한다.</summary>
    internal static bool TryReadReward(JObject entry, out PlayerReward reward)
    {
        reward = default;
        if (entry.Count == 1 && TryReadPositiveInteger(entry["gold"], out int gold))
        {
            reward = new PlayerReward(PlayerRewardType.Gold, null, gold);
            return true;
        }
        if (entry.Count != 2 || !TryReadPositiveInteger(entry["itemId"], out int id) ||
            !TryReadPositiveInteger(entry["amount"], out int amount) || !ItemCatalog.TryGetItem(id, out ItemConfig item))
        {
            return false;
        }

        reward = new PlayerReward(PlayerRewardType.Item, item, amount);
        return true;
    }

    /// <summary>문자열과 소수, 인벤토리의 정수 범위를 넘어선 수량을 거부한다.</summary>
    internal static bool TryReadPositiveInteger(JToken token, out int value)
    {
        value = 0;
        return token?.Type == JTokenType.Integer && int.TryParse(token.ToString(), out value) && value > 0;
    }
}

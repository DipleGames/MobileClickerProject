using System;

// JsonUtility는 JSON 키와 필드명을 그대로 대응시킨다.
[Serializable]
internal sealed class ShopSession
{
    public string token; // 상점 요청 전용 단기 세션이다.
    public string playerId; // 로그인한 Google Play Games 프로필과 대조한다.
    public string accountKey; // Google Play 구매에 연결할 익명 계정 키다.
}

[Serializable]
internal sealed class ShopCatalog
{
    public DiamondPack[] products; // 스토어에 조회할 다이아 상품이다.
    public ItemOffer[] offers; // 다이아로 교환할 아이템 목록이다.
}

[Serializable]
internal sealed class PurchasePreparation
{
    public string intentId; // 서버가 결제창을 열기 전에 저장한 지급 조건의 일회용 참조다.
}

internal sealed class OfferChangedException : Exception
{
}

[Serializable]
internal sealed class DiamondPack
{
    public string id; // Google Play 상품 ID다.
    public int amount; // 서버가 지급할 다이아 수다.
#if UNITY_EDITOR
    public string previewPrice; // 모의 상품의 예시 가격이며 기기에서는 스토어 가격만 쓴다.
#endif
}

[Serializable]
internal sealed class ItemOffer
{
    public string id; // 서버가 구분하는 교환 상품이다.
    public int itemId; // 인벤토리의 영구 ID다.
    public int count; // 한 번에 받는 수량이다.
    public int cost; // 한 번에 차감할 다이아 수다.
}

[Serializable]
internal sealed class DiamondWallet
{
    public long balance; // 서버에서 확인한 현재 잔액이다.
    public long revision; // 오래된 응답과 이중 차감을 차단한다.
    public ItemDelivery pending; // 서버에 수령을 알리기 전까지 유지할 교환이다.
    public long lastDelivery; // 서버에서 마지막으로 저장을 확인한 교환 번호다.
    public string claimHash; // 이전 버전에서 선점 절차 없이 저장한 교환을 구분한다.
}

[Serializable]
internal sealed class ItemDelivery
{
    public long sequence; // 아이템과 함께 저장할 교환 번호다.
    public int itemId; // 지급 대상 아이템 ID다.
    public int count; // 지급 수량이다.
}

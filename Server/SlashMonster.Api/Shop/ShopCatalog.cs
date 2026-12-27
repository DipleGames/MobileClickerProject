namespace SlashMonster.Shop;

public sealed record DiamondPack(string Id, int Amount)
{
#if DEBUG
    public string? PreviewPrice { get; init; } // 에디터에서 상품 카드에 표시할 예시 가격이다.
#endif
}
public sealed record ItemOffer(string Id, int ItemId, int Count, int Cost);

/// <summary>서버가 정한 가격과 지급 수량을 읽는다. 판매 설정이 없으면 결제를 열지 않는다.</summary>
public sealed class ShopCatalog
{
    public DiamondPack[] Products { get; init; } = [];
    public ItemOffer[] Offers { get; init; } = [];

    /// <summary>실제 판매 설정에 개발 전용 상품이 섞이거나 같은 ID가 두 번 등록되는 것을 막는다.</summary>
    public void Validate(bool local)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        if (Products.Length == 0 || Offers.Length == 0 ||
            Products.Any(p => p.Amount <= 0 || !ids.Add(p.Id)) ||
            Offers.Any(o => o.ItemId is < 1 or > 3 || o.Count <= 0 || o.Cost <= 0 || !ids.Add(o.Id)) ||
            ids.Any(id => string.IsNullOrWhiteSpace(id) || id.Length > 120 ||
                (!local && id.StartsWith("demo_", StringComparison.Ordinal))))
        {
            throw new InvalidOperationException("상점 상품 ID, 지급량과 교환 가격을 확인하세요.");
        }
    }
}

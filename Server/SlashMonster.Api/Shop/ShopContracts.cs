namespace SlashMonster.Shop;

public sealed record LoginRequest(string Code);
public sealed record ShopSession(string Token, string PlayerId, string AccountKey, DateTimeOffset ExpiresAt);
public sealed record PurchaseRequest(string ProductId, string PurchaseToken);
public sealed record PreparePurchaseRequest(string ProductId, int Amount, string? PreviewPrice = null);
public sealed record PurchaseIntent(string Id, string AccountKey, string ProductId, int Amount, DateTimeOffset CreatedAt);
public sealed record VerifiedPurchase(string? OrderKey, string IntentId);
public sealed record ExchangeRequest(string OfferId, long Revision, int ItemId, int Count, int Cost,
    int Quantity = 1, long LastDelivery = 0);
public sealed record ClaimRequest(long Sequence, long LastDelivery, string ClaimId);
public sealed record DeliveryRequest(long Sequence);

public sealed record ItemDelivery(long Sequence, int ItemId, int Count);
public sealed record Wallet(long Balance = 0, long Revision = 0, ItemDelivery? Pending = null,
    long LastDelivery = 0, string? ClaimHash = null);
public sealed record Receipt(string AccountKey, string ProductId, long Delta, long Revision,
    ItemDelivery? Delivery, DateTimeOffset CreatedAt, DateTimeOffset? RevokedAt = null, string? OrderKey = null);
public sealed record WalletChange(Wallet Wallet, Receipt? Receipt = null);

/// <summary>클라이언트가 보낸 계정 ID 대신 인증한 플레이어의 세션으로 지갑을 찾는다.</summary>
public interface IShopIdentity
{
    /// <summary>일회용 인증 코드를 짧은 수명의 상점 세션으로 바꾼다.</summary>
    Task<ShopSession> SignInAsync(string code, CancellationToken cancellation);

    /// <summary>만료되지 않은 세션의 계정 키만 반환한다.</summary>
    Task<string?> FindAccountAsync(string token, CancellationToken cancellation);
}

public interface IPurchaseVerifier
{
    /// <summary>스토어에서 직접 검증한 주문 해시와 결제 시작 당시의 프로필 참조를 반환한다.</summary>
    Task<VerifiedPurchase> VerifyAsync(string accountKey, PurchaseRequest request, CancellationToken cancellation);
}

public interface IRefundStore
{
    /// <summary>구매 기록과 잔액을 함께 변경하고 실제 회수한 경우에만 true를 반환한다.</summary>
    Task<bool> RevokeAsync(string receiptKey, CancellationToken cancellation);
}

public interface IWalletStore
{
    /// <summary>저장된 잔액과 로컬 저장을 기다리는 아이템을 읽는다.</summary>
    Task<Wallet> ReadAsync(string accountKey, CancellationToken cancellation);

    /// <summary>결제창을 열기 전에 인증된 계정의 지급 조건을 보관한다.</summary>
    Task CreateIntentAsync(PurchaseIntent intent, CancellationToken cancellation);

    /// <summary>거래 중복 검사와 지급 조건 사용, 지갑 변경과 영수증 생성을 함께 처리한다. 변경 함수는 재호출될 수 있다.</summary>
    Task<Wallet> UpdateAsync(string accountKey, string? receiptKey,
        Func<Wallet, Receipt?, PurchaseIntent?, WalletChange> change, CancellationToken cancellation, string? intentId = null);
}

/// <summary>상점에서 사용자에게 전달할 수 있는 오류 코드만 보관한다.</summary>
public sealed class ShopException(int status, string code) : Exception(code)
{
    public int Status { get; } = status;
}

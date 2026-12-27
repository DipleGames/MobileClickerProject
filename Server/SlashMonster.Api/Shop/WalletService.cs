using System.Security.Cryptography;
using System.Text;

namespace SlashMonster.Shop;

/// <summary>다이아 지급, 교환과 저장 확인 규칙을 스토어 및 데이터베이스 구현과 분리한다.</summary>
public sealed class WalletService(ShopCatalog catalog, IPurchaseVerifier verifier, IWalletStore store)
{
    /// <summary>플레이어 ID와 구매 토큰 원문을 문서 경로나 게임 로그에 남기지 않는다.</summary>
    internal static string GetKey(string value)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    /// <summary>지급과 회수가 같은 구매 문서를 참조하도록 한다.</summary>
    internal static string GetPurchaseKey(string token)
    {
        return "play-" + GetKey(token);
    }

    /// <summary>표시한 조건이 아직 유효할 때만 서버 상품표의 지급량을 일회용 참조와 함께 저장한다.</summary>
    public async Task<string> PreparePurchaseAsync(string account, PreparePurchaseRequest request, CancellationToken cancellation)
    {
        DiamondPack? product = catalog.Products.FirstOrDefault(p => p.Id == request.ProductId);
        if (product == null || product.Amount != request.Amount)
        {
            throw new ShopException(409, "offer_changed");
        }
#if DEBUG
        if (product.PreviewPrice != request.PreviewPrice)
        {
            throw new ShopException(409, "offer_changed");
        }
#endif
        string id = Guid.NewGuid().ToString("N");
        var intent = new PurchaseIntent(id, account, product.Id, product.Amount, DateTimeOffset.UtcNow);
        await store.CreateIntentAsync(intent, cancellation);
        return id;
    }

    /// <summary>이미 시작된 주문은 재배포 후에도 스토어가 돌려준 참조의 지급량으로 한 번만 처리한다.</summary>
    public async Task<Wallet> CreditAsync(string account, PurchaseRequest request, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(request.ProductId) || request.ProductId.Length > 120 ||
            string.IsNullOrEmpty(request.PurchaseToken) || request.PurchaseToken.Length > 4096 ||
            request.PurchaseToken is "." or ".." || request.PurchaseToken.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)))
        {
            throw new ShopException(400, "invalid_purchase");
        }

        VerifiedPurchase purchase = await verifier.VerifyAsync(account, request, cancellation);
        string key = GetPurchaseKey(request.PurchaseToken);
        return await store.UpdateAsync(account, key, (wallet, previous, intent) =>
        {
            if (previous?.RevokedAt != null)
            {
                throw new ShopException(409, "purchase_revoked");
            }
            if (previous != null)
            {
                if (previous.AccountKey != account || previous.ProductId != request.ProductId ||
                    (previous.OrderKey != null && previous.OrderKey != purchase.OrderKey))
                {
                    throw new ShopException(409, "purchase_mismatch");
                }
                return new WalletChange(wallet);
            }

            if (intent == null || intent.Id != purchase.IntentId || intent.AccountKey != account ||
                intent.ProductId != request.ProductId || intent.Amount <= 0)
            {
                throw new ShopException(409, "purchase_mismatch");
            }
            long balance = checked(wallet.Balance + intent.Amount);
            Wallet updated = wallet with { Balance = balance, Revision = wallet.Revision + 1 };
            var receipt = new Receipt(account, intent.ProductId, intent.Amount, updated.Revision, null,
                DateTimeOffset.UtcNow, OrderKey: purchase.OrderKey);
            return new WalletChange(updated, receipt);
        }, cancellation, purchase.IntentId);
    }

    /// <summary>확인창의 상품, 단가, 지급량과 지갑 정보를 대조하고 전체 수량을 한 번에 차감한다.</summary>
    public Task<Wallet> ExchangeAsync(string account, ExchangeRequest request, CancellationToken cancellation)
    {
        ItemOffer? offer = catalog.Offers.FirstOrDefault(o => o.Id == request.OfferId);
        if (offer == null || offer.Cost != request.Cost || offer.ItemId != request.ItemId || offer.Count != request.Count)
        {
            throw new ShopException(409, "offer_changed");
        }

        if (request.Revision < 0 || request.LastDelivery < 0 || request.LastDelivery > request.Revision)
        {
            throw new ShopException(400, "invalid_revision");
        }
        if (request.Quantity < 1 || request.Quantity > int.MaxValue / offer.Count)
        {
            throw new ShopException(400, "invalid_quantity");
        }

        int count = offer.Count * request.Quantity;
        long cost = (long)offer.Cost * request.Quantity;
        string key = $"exchange-{account}-{request.Revision}";
        return store.UpdateAsync(account, key, (wallet, previous, _) =>
        {
            if (previous != null && previous.ProductId == offer.Id && previous.Delta == -cost &&
                previous.Delivery?.ItemId == offer.ItemId && previous.Delivery.Count == count)
            {
                return new WalletChange(wallet);
            }
            if (previous != null || wallet.Revision != request.Revision || wallet.Pending != null)
            {
                throw new ShopException(409, "wallet_changed");
            }
            CheckHistory(wallet, request.LastDelivery);
            if (wallet.Balance < cost)
            {
                throw new ShopException(409, "insufficient_balance");
            }

            long next = wallet.Revision + 1;
            var delivery = new ItemDelivery(next, offer.ItemId, count);
            var updated = wallet with { Balance = wallet.Balance - cost, Revision = next, Pending = delivery };
            var receipt = new Receipt(account, offer.Id, -cost, next, delivery, DateTimeOffset.UtcNow);
            return new WalletChange(updated, receipt);
        }, cancellation);
    }

    /// <summary>기존 지갑은 첫 수령 확인부터 서버와 저장본의 번호를 대조한다.</summary>
    private static void CheckHistory(Wallet wallet, long lastDelivery)
    {
        if (lastDelivery < 0 || lastDelivery > wallet.Revision ||
            (wallet.LastDelivery != 0 && wallet.LastDelivery != lastDelivery))
        {
            throw new ShopException(409, "history_mismatch");
        }
    }

    /// <summary>충전 참조 없이 수령 기기만 선점한다. 같은 기기의 응답 유실은 그대로 재시도할 수 있다.</summary>
    public Task<Wallet> ClaimAsync(string account, ClaimRequest request, CancellationToken cancellation)
    {
        if (request.Sequence <= 0 || request.LastDelivery < 0 || request.LastDelivery >= request.Sequence ||
            !Guid.TryParseExact(request.ClaimId, "N", out Guid claim) || claim == Guid.Empty)
        {
            throw new ShopException(400, "invalid_claim");
        }
        string hash = GetKey(claim.ToString("N"));
        return store.UpdateAsync(account, null, (wallet, _, _) =>
        {
            if (wallet.Pending?.Sequence != request.Sequence)
            {
                throw new ShopException(409, "wallet_changed");
            }
            CheckHistory(wallet, request.LastDelivery);
            if (wallet.ClaimHash != null && wallet.ClaimHash != hash)
            {
                throw new ShopException(409, "claimed_elsewhere");
            }
            return new WalletChange(wallet with { ClaimHash = hash });
        }, cancellation);
    }

    /// <summary>충전 참조 없이 선점된 교환만 완료하고 늦게 도착한 확인으로 다음 교환을 지우지 않는다.</summary>
    public Task<Wallet> CompleteDeliveryAsync(string account, DeliveryRequest request, CancellationToken cancellation)
    {
        if (request.Sequence <= 0)
        {
            throw new ShopException(400, "invalid_delivery");
        }
        return store.UpdateAsync(account, null, (wallet, _, _) =>
        {
            if (wallet.Pending?.Sequence != request.Sequence)
            {
                return new WalletChange(wallet);
            }
            if (string.IsNullOrEmpty(wallet.ClaimHash))
            {
                throw new ShopException(409, "delivery_not_claimed");
            }
            return new WalletChange(wallet with
            {
                Pending = null, ClaimHash = null, LastDelivery = request.Sequence, Revision = wallet.Revision + 1
            });
        }, cancellation);
    }
}

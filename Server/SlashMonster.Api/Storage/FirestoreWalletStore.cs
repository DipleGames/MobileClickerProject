using System.Text.Json;
using Google.Cloud.Firestore;

namespace SlashMonster.Shop;

/// <summary>지갑과 전역 거래 기록을 같은 Firestore 트랜잭션에서 갱신한다.</summary>
internal sealed class FirestoreWalletStore(ShopCollections collections) : IWalletStore, IRefundStore
{
    /// <summary>첫 접속은 쓰기 없이 빈 지갑으로 시작한다.</summary>
    public async Task<Wallet> ReadAsync(string accountKey, CancellationToken cancellation)
    {
        var wallet = collections.Wallets.Document(accountKey);
        return ReadDocument<Wallet>(await wallet.GetSnapshotAsync(cancellation)) ?? new Wallet();
    }

    /// <summary>운영자 요청 시에만 주문과 계정 거래 이력을 같은 시점에 읽는다. 환불이나 잔액 변경은 실행하지 않는다.</summary>
    internal Task<RefundReview> ReviewAsync(string orderKey, CancellationToken cancellation)
    {
        var receipts = collections.Receipts;
        var target = receipts.WhereEqualTo("orderKey", orderKey).Limit(2);
        return collections.Database.RunTransactionAsync(async transaction =>
        {
            var matches = await transaction.GetSnapshotAsync(target, cancellation);
            if (matches.Count != 1)
            {
                return RefundReview.NeedsReview;
            }
            Receipt? purchase = ReadDocument<Receipt>(matches.Documents[0]);
            if (purchase == null || purchase.OrderKey != orderKey || string.IsNullOrEmpty(purchase.AccountKey))
            {
                return RefundReview.NeedsReview;
            }

            var walletRef = collections.Wallets.Document(purchase.AccountKey);
            Wallet? wallet = ReadDocument<Wallet>(await transaction.GetSnapshotAsync(walletRef, cancellation));
            if (wallet == null)
            {
                return RefundReview.NeedsReview;
            }
            var query = receipts.WhereEqualTo("accountKey", purchase.AccountKey);
            var history = await transaction.GetSnapshotAsync(query, cancellation);
            return Refund.Review(wallet, purchase, history.Documents.Select(doc => ReadDocument<Receipt>(doc)!).ToList());
        }, cancellationToken: cancellation);
    }

    /// <summary>다른 인스턴스와 재배포 후에도 조회할 수 있도록 결제 시작 조건을 새 문서에 기록한다.</summary>
    public Task CreateIntentAsync(PurchaseIntent intent, CancellationToken cancellation)
    {
        return collections.Intents.Document(intent.Id).CreateAsync(new
        {
            createdAt = FieldValue.ServerTimestamp,
            json = JsonSerializer.Serialize(intent)
        }, cancellation);
    }

    /// <summary>지갑과 영수증을 함께 저장하고 새로 지급할 때만 일회용 결제 참조를 소진한다.</summary>
    public Task<Wallet> UpdateAsync(string accountKey, string? receiptKey,
        Func<Wallet, Receipt?, PurchaseIntent?, WalletChange> change, CancellationToken cancellation, string? intentId = null)
    {
        var walletRef = collections.Wallets.Document(accountKey);
        var receiptRef = receiptKey == null ? null : collections.Receipts.Document(receiptKey);
        var intentRef = intentId == null ? null : collections.Intents.Document(intentId);

        return collections.Database.RunTransactionAsync(async transaction =>
        {
            Wallet wallet = ReadDocument<Wallet>(await transaction.GetSnapshotAsync(walletRef, cancellation)) ?? new Wallet();
            Receipt? receipt = receiptRef == null ? null :
                ReadDocument<Receipt>(await transaction.GetSnapshotAsync(receiptRef, cancellation));

            PurchaseIntent? intent = intentRef == null || receipt != null ? null :
                ReadDocument<PurchaseIntent>(await transaction.GetSnapshotAsync(intentRef, cancellation));
            WalletChange result = change(wallet, receipt, intent);
            if (result.Wallet != wallet)
            {
                transaction.Set(walletRef, new { json = JsonSerializer.Serialize(result.Wallet) });
            }
            if (result.Receipt != null)
            {
                if (intentRef != null)
                {
                    transaction.Delete(intentRef);
                }
                transaction.Create(receiptRef!, new
                {
                    accountKey,
                    orderKey = result.Receipt.OrderKey,
                    createdAt = FieldValue.ServerTimestamp,
                    json = JsonSerializer.Serialize(result.Receipt)
                });
            }
            return result.Wallet;
        }, cancellationToken: cancellation);
    }

    /// <summary>원거래에 기록된 계정만 회수한다. 지급과 환불이 경합하면 같은 문서에서 다시 판정한다.</summary>
    public Task<bool> RevokeAsync(string receiptKey, CancellationToken cancellation)
    {
        var receiptRef = collections.Receipts.Document(receiptKey);
        return collections.Database.RunTransactionAsync(async transaction =>
        {
            Receipt? original = ReadDocument<Receipt>(await transaction.GetSnapshotAsync(receiptRef, cancellation));
            Receipt? revoked = Refund.MarkRevoked(original);
            if (revoked == null)
            {
                return false;
            }
            if (original != null)
            {
                var walletRef = collections.Wallets.Document(original.AccountKey);
                Wallet wallet = ReadDocument<Wallet>(await transaction.GetSnapshotAsync(walletRef, cancellation))
                    ?? throw new InvalidDataException("충전 지갑이 없습니다.");
                Wallet updated = Refund.Debit(wallet, original);
                transaction.Set(walletRef, new { json = JsonSerializer.Serialize(updated) });
            }

            transaction.Set(receiptRef, new
            {
                revokedAt = FieldValue.ServerTimestamp,
                json = JsonSerializer.Serialize(revoked)
            }, SetOptions.MergeAll);
            return original != null;
        }, cancellationToken: cancellation);
    }

    /// <summary>이미 존재하는 문서를 역직렬화할 수 없을 때 잔액을 초기화하지 않는다.</summary>
    private static T? ReadDocument<T>(DocumentSnapshot snapshot) where T : class
    {
        if (!snapshot.Exists)
        {
            return null;
        }
        return JsonSerializer.Deserialize<T>(snapshot.GetValue<string>("json")) ?? throw new InvalidDataException();
    }
}

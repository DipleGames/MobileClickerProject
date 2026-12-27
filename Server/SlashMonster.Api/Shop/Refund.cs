namespace SlashMonster.Shop;

internal enum RefundReview
{
    NeedsReview,
    AlreadyRevoked,
    Used,
    Unused
}

/// <summary>스토어의 회수 통지가 지급보다 일찍 도착해도 같은 토큰으로 재지급할 수 없게 한다.</summary>
internal static class Refund
{
    /// <summary>먼저 충전한 순으로 사용한다. 이전 유효 충전량을 초과해 교환했다면 이후 재충전과 무관하게 사용한 주문이다.</summary>
    internal static RefundReview Review(Wallet wallet, Receipt target, IReadOnlyList<Receipt> history)
    {
        if (target.RevokedAt != null)
        {
            return RefundReview.AlreadyRevoked;
        }
        if (wallet.Pending != null || target.Delta <= 0 || target.OrderKey == null ||
            !history.Contains(target) || history.Select(r => r.Revision).Distinct().Count() != history.Count)
        {
            return RefundReview.NeedsReview;
        }

        long balance = 0;
        long earlier = 0;
        long spent = 0;
        long revision = 0;
        foreach (Receipt receipt in history)
        {
            if (receipt.AccountKey != target.AccountKey || receipt.Revision < 1 || receipt.Revision > wallet.Revision ||
                receipt.Delta == 0 || (receipt.Delta < 0) != (receipt.Delivery != null))
            {
                return RefundReview.NeedsReview;
            }

            // 완료된 교환은 차감과 수령, 회수된 충전은 지급과 회수로 두 번씩 버전이 증가한다.
            revision += receipt.Delivery != null || receipt.RevokedAt != null ? 2 : 1;
            if (receipt.RevokedAt != null)
            {
                continue;
            }
            balance = checked(balance + receipt.Delta);
            if (receipt.Delta < 0)
            {
                spent = checked(spent - receipt.Delta);
            }
            else if (receipt.Revision < target.Revision)
            {
                earlier = checked(earlier + receipt.Delta);
            }
        }

        if (balance != wallet.Balance || revision != wallet.Revision)
        {
            return RefundReview.NeedsReview;
        }
        return spent > earlier ? RefundReview.Used : RefundReview.Unused;
    }

    /// <summary>아직 지급 기록이 없으면 회수 표시만 남기고, 이미 처리한 토큰은 건너뛴다.</summary>
    internal static Receipt? MarkRevoked(Receipt? purchase)
    {
        if (purchase?.RevokedAt != null)
        {
            return null;
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (purchase == null)
        {
            return new Receipt("", "", 0, 0, null, now, now);
        }
        if (purchase.Delta <= 0 || purchase.Delivery != null || string.IsNullOrEmpty(purchase.AccountKey))
        {
            throw new InvalidDataException("충전 기록을 확인할 수 없습니다.");
        }
        return purchase with { RevokedAt = now };
    }

    /// <summary>판매량 변경과 무관하게 원래 지급량을 회수하고 미수령 아이템은 유지한다.</summary>
    internal static Wallet Debit(Wallet wallet, Receipt purchase)
    {
        if (wallet.Revision < purchase.Revision)
        {
            throw new InvalidDataException("지갑과 충전 기록의 순서가 맞지 않습니다.");
        }
        return wallet with { Balance = checked(wallet.Balance - purchase.Delta), Revision = wallet.Revision + 1 };
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using SlashMonster.Shop;

/// <summary>임시 지갑과 모의 Play 응답만 사용하는 중단 복구 테스트다.</summary>
internal static class RecoveryTests
{
    private const string _account = "editor-guest"; // 임시 지갑에서 사용할 단일 모의 계정이다.

    /// <summary>요청 한도와 비정상 결제, 복구를 기존 에디터 지갑과 분리해서 확인한다.</summary>
    private static async Task Main()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("slash-shop-");
        try
        {
            CheckRequestLimits();
            CheckPlayPurchases();
            CheckRetrySchedule();
            CheckRefundReview();
            await CheckRecoveryAsync(root.FullName);
            Console.WriteLine("All recovery checks passed.");
        }
        finally
        {
            string data = Path.Combine(root.FullName, "App_Data");
            if (Directory.Exists(data))
            {
                File.Delete(Path.Combine(data, "editor-wallet.json"));
                File.Delete(Path.Combine(data, "editor-wallet.json.tmp"));
                Directory.Delete(data);
            }
            root.Delete();
        }
    }

    /// <summary>실제 Google 요청 없이 테스트 구매의 계정과 결제 참조, 상태와 지급 조건을 대조한다.</summary>
    private static void CheckPlayPurchases()
    {
        const string valid = """
            {"orderId":"order","testPurchaseContext":{},"obfuscatedExternalAccountId":"editor-guest",
             "obfuscatedExternalProfileId":"0123456789abcdef0123456789abcdef",
             "purchaseStateContext":{"purchaseState":"PURCHASED"},
             "productLineItem":[{"productId":"pack","productOfferDetails":{
                "quantity":1,"consumptionState":"CONSUMPTION_STATE_YET_TO_BE_CONSUMED"}}]}
            """;
        using var doc = JsonDocument.Parse(valid);
        Check(GooglePurchaseVerifier.ValidatePurchase(doc.RootElement, _account, "pack", true) ==
            new VerifiedPurchase(WalletService.GetKey("order"), "0123456789abcdef0123456789abcdef"), "verified Play order");
        foreach (var sample in new[]
        {
            ("null", true),
            (valid.Replace("obfuscatedExternalProfileId", "missing"), true),
            (valid.Replace("0123456789abcdef", "invalid"), true),
            (valid.Replace("\"order\"", "123"), true),
            (valid.Replace("purchaseState\"", "missing\""), true),
            (valid.Replace("productId", "missing"), true),
            (valid.Replace("consumptionState", "missing"), true),
            (valid.Replace(":1,", ":\"1\","), true),
            (valid.Replace(":1,", ":4294967297,"), true),
            (valid, false),
            (valid.Replace("editor-guest", "another"), true),
            (valid.Replace("PURCHASED", "PENDING"), true),
            (valid.Replace("pack", "other"), true),
            (valid.Replace(":1,", ":2,"), true),
            (valid.Replace("YET_TO_BE_CONSUMED", "CONSUMED"), true)
        })
        {
            using var invalid = JsonDocument.Parse(sample.Item1);
            try
            {
                GooglePurchaseVerifier.ValidatePurchase(invalid.RootElement, _account, "pack", sample.Item2);
                throw new InvalidOperationException("Ineligible Play order was accepted");
            }
            catch (ShopException error) when (error.Status == 409)
            {
                // 검증 단계에서 중단되어야 지갑 변경으로 넘어가지 않는다.
            }
        }
        Console.WriteLine("PASS Play account, state, product, quantity, consumption and test isolation");
    }

    /// <summary>로그인 및 구매 제한이 다른 계정이나 수령 복구를 가로막지 않는지 확인한다.</summary>
    private static void CheckRequestLimits()
    {
        using var limits = new ShopRequestLimits();
        var context = new DefaultHttpContext();
        context.Request.Path = "/shop/session";
        for (int i = 0; i < 60; i++)
        {
            Check(limits.CheckRequest(context) == null, "login allowance");
        }
        Check(limits.CheckRequest(context) is IStatusCodeHttpResult { StatusCode: 429 }, "login limit");
        context.Request.Path = "/shop/purchases";
        Check(limits.CheckRequest(context) == null, "independent endpoint");
        for (int i = 0; i < 10; i++)
        {
            Check(limits.CheckAccount(context, _account, true) == null, "payment allowance");
        }
        Check(limits.CheckAccount(context, _account, true) is IStatusCodeHttpResult { StatusCode: 429 }, "payment limit");
        Check(context.Response.Headers.RetryAfter.Count == 1, "retry after");
        Check(limits.CheckAccount(context, "another", true) == null, "other account");
        Check(limits.CheckAccount(context, _account, false) == null, "delivery after payment limit");
        Console.WriteLine("PASS independent login, account, payment and delivery limits");
    }

    /// <summary>실패가 겹쳐도 예약이 밀리지 않으며 시도 횟수에 상한이 있는지 확인한다.</summary>
    private static void CheckRetrySchedule()
    {
        var recovery = new ShopRecovery();
        Check(!recovery.TryBegin(10), "idle");
        Check(recovery.Schedule(10) && recovery.Schedule(11) && !recovery.TryBegin(11), "coalesce");
        Check(recovery.TryBegin(12) && !recovery.TryBegin(12), "retry once");
        Check(recovery.Schedule(12) && !recovery.TryBegin(16) && recovery.TryBegin(17), "second retry");
        Check(recovery.Schedule(17) && !recovery.TryBegin(31) && recovery.TryBegin(32), "third retry");
        Check(!recovery.Schedule(33), "retry bound");
        recovery.Reset();
        Check(recovery.Schedule(33), "manual reset");
        Console.WriteLine("PASS bounded retry");
    }

    /// <summary>단순 변심 검토가 외부 회수와 별개이며 재충전으로 예전 주문을 미사용으로 바꿀 수 없는지 확인한다.</summary>
    private static void CheckRefundReview()
    {
        var now = DateTimeOffset.UtcNow;
        var pack = new Receipt(_account, "pack", 1200, 1, null, now, OrderKey: "first");
        var delivery = new ItemDelivery(2, 1, 1000);
        var exchange = new Receipt(_account, "stone", -1000, 2, delivery, now);
        var refill = new Receipt(_account, "pack", 1200, 4, null, now, OrderKey: "second");
        var wallet = new Wallet(200, 3, LastDelivery: 2);
        Check(Refund.Review(new Wallet(1200, 1), pack, [pack]) == RefundReview.Unused, "unused pack");
        Check(Refund.Review(new Wallet(200, 2, delivery), pack, [pack, exchange]) == RefundReview.NeedsReview, "pending");
        Check(Refund.Review(wallet, pack, [pack, exchange]) == RefundReview.Used, "spent 1000 of 1200");
        Check(wallet.Balance == 200, "no debit on review");
        var toppedUp = wallet with { Balance = 1400, Revision = 4 };
        Check(Refund.Review(toppedUp, pack, [pack, exchange, refill]) == RefundReview.Used, "used after refill");
        Check(Refund.Review(toppedUp, refill, [pack, exchange, refill]) == RefundReview.Unused, "unused refill");
        Check(Refund.Review(toppedUp, refill, [refill]) == RefundReview.NeedsReview, "missing history");
        var reversed = pack with { RevokedAt = now };
        var offset = toppedUp with { Balance = 200, Revision = 5 };
        Check(Refund.Review(offset, reversed, [reversed, exchange, refill]) == RefundReview.AlreadyRevoked, "revoked");
        Check(Refund.Review(offset, refill, [reversed, exchange, refill]) == RefundReview.Used, "offset");
        Console.WriteLine("PASS ordinary refund excluded after spending 1000 of 1200, balance stays 200");
    }

    /// <summary>상품 변경 전후의 지급량과 재시작 복구, 중복 차단과 구버전 지갑을 확인한다.</summary>
    private static async Task CheckRecoveryAsync(string root)
    {
        var environment = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = root }).Environment;
        var catalog = new ShopCatalog
        {
            Products = [new DiamondPack("pack", 1200)],
            Offers = [new ItemOffer("stone", 1, 10, 10)]
        };
        catalog.Validate(true);
        var store = new EditorShop(environment);
        var service = new WalletService(catalog, store, store);
        var prepare = new PreparePurchaseRequest("pack", 1200);
        string intent = await service.PreparePurchaseAsync(_account, prepare, default);
        var credit = new PurchaseRequest("pack", "editor-" + intent);
        Wallet legacy = JsonSerializer.Deserialize<Wallet>("""{"Balance":10,"Revision":2,"Pending":null}""")!;
        Check(legacy.LastDelivery == 0 && legacy.ClaimHash == null && legacy.Balance == 10, "old wallet");
        Check(ShopRecovery.GetStep(1, 0, 0, 2) == DeliveryStep.Ready, "legacy marker");
        foreach (string token in new[] { "", "..", "a b", "a\nb", new string('a', 4097) })
        {
            await ExpectErrorAsync("invalid_purchase", () =>
                service.CreditAsync(_account, credit with { PurchaseToken = token }, default));
        }
        await ExpectErrorAsync("purchase_mismatch", () =>
            service.CreditAsync(_account, credit with { ProductId = "missing" }, default));
        await ExpectErrorAsync("purchase_mismatch", () => service.CreditAsync("other", credit, default));
        await ExpectErrorAsync("purchase_mismatch", () =>
            service.CreditAsync(_account, new PurchaseRequest("pack", "editor-" + Guid.NewGuid().ToString("N")), default));
        await ExpectErrorAsync("offer_changed", () =>
            service.PreparePurchaseAsync(_account, prepare with { ProductId = "missing" }, default));
        var invalid = new ExchangeRequest("stone", 0, 1, 10, 10);
        await ExpectErrorAsync("offer_changed", () => service.ExchangeAsync(_account, invalid with { Cost = 1 }, default));
        await ExpectErrorAsync("invalid_quantity", () => service.ExchangeAsync(_account, invalid with { Quantity = int.MaxValue }, default));
        await ExpectErrorAsync("invalid_revision", () => service.ExchangeAsync(_account, invalid with { Revision = -1 }, default));
        await ExpectErrorAsync("invalid_delivery", () => service.CompleteDeliveryAsync(_account, new DeliveryRequest(0), default));
        Check(await store.ReadAsync(_account, default) == new Wallet(), "unchanged wallet");
        Console.WriteLine("PASS rejected malformed purchases, offer, quantity and revision without wallet changes");
        var changed = new ShopCatalog { Products = [new DiamondPack("pack", 1000)], Offers = catalog.Offers };
        store = new EditorShop(environment);
        service = new WalletService(changed, store, store);
        await ExpectErrorAsync("offer_changed", () => service.PreparePurchaseAsync(_account, prepare, default));
        Check((await service.CreditAsync(_account, credit, default)).Balance == 1200, "original terms");
        Check((await service.CreditAsync(_account, credit, default)).Revision == 1, "single credit");
        var repeated = new WalletService(changed, new FixedPurchase(intent), store);
        await ExpectErrorAsync("purchase_mismatch", () => repeated.CreditAsync(_account,
            new PurchaseRequest("pack", "second-order"), default));
        Console.WriteLine("PASS stale confirmation rejected, original 1200 preserved after restart at 1000, intent reuse blocked");

        store = new EditorShop(environment);
        service = new WalletService(catalog, store, store);
        Wallet wallet = await service.CreditAsync(_account, credit, default);
        Check(wallet.Balance == 1200 && wallet.Revision == 1, "replay after credit");
        await ExpectErrorAsync("purchase_mismatch", () => service.CreditAsync("other", credit, default));
        Console.WriteLine("PASS restart after credit and account guard");

        var exchange = new ExchangeRequest("stone", wallet.Revision, 1, 10, 10, 100);
        await service.ExchangeAsync(_account, exchange, default);
        store = new EditorShop(environment);
        service = new WalletService(catalog, store, store);
        wallet = await service.ExchangeAsync(_account, exchange, default);
        Check(wallet.Balance == 200 && wallet.Pending?.Count == 1000, "lost exchange response");
        long sequence = wallet.Pending!.Sequence;
        Check(ShopRecovery.GetStep(0, 0, sequence, wallet.Revision) == DeliveryStep.Claim, "recover unclaimed");
        var claim = new ClaimRequest(sequence, 0, Guid.NewGuid().ToString("N"));
        await service.ClaimAsync(_account, claim, default);
        store = new EditorShop(environment);
        service = new WalletService(catalog, store, store);
        Wallet retry = await service.ClaimAsync(_account, claim, default);
        Check(retry.Pending == wallet.Pending && retry.Balance == 200, "write failed before save");
        var other = claim with { ClaimId = Guid.NewGuid().ToString("N") };
        await ExpectErrorAsync("claimed_elsewhere", () => service.ClaimAsync(_account, other, default));
        await ExpectErrorAsync("wallet_changed", () => service.ExchangeAsync(_account, exchange with { Revision = retry.Revision }, default));
        Check(ShopRecovery.GetStep(sequence, 0, sequence, retry.Revision) == DeliveryStep.Confirm, "save before ack");
        Console.WriteLine("PASS lost exchange response, interrupted save and device conflict");

        var early = new PurchaseRequest("pack", "editor-" + Guid.NewGuid().ToString("N"));
        using var http = new HttpClient(new PlayPages(credit.PurchaseToken, early.PurchaseToken));
        var sync = new VoidedPurchaseSync(http, store);
        Check(await sync.RunAsync(_ => Task.FromResult("mock"), default) == 1, "first refund");
        Check(await sync.RunAsync(_ => Task.FromResult("mock"), default) == 0, "duplicate refund");
        wallet = await store.ReadAsync(_account, default);
        Check(wallet.Balance == -1000 && wallet.Pending?.Sequence == sequence && wallet.ClaimHash == retry.ClaimHash, "debt and pending");
        await ExpectErrorAsync("purchase_revoked", () => service.CreditAsync(_account, credit, default));
        await ExpectErrorAsync("purchase_revoked", () => service.CreditAsync(_account, early, default));
        Console.WriteLine("PASS paginated refunds, duplicate and pre-credit revocation");

        var ack = new DeliveryRequest(sequence);
        wallet = await service.CompleteDeliveryAsync(_account, ack, default);
        Check(wallet.LastDelivery == sequence && wallet.Pending == null && wallet.ClaimHash == null, "ack");
        Check(await service.CompleteDeliveryAsync(_account, ack, default) == wallet, "duplicate ack");
        Check(ShopRecovery.GetStep(0, sequence, 0, wallet.Revision) == DeliveryStep.WaitForSync, "old device save");
        Check(ShopRecovery.GetStep(sequence, sequence, 0, wallet.Revision) == DeliveryStep.Ready, "synced device");
        var next = exchange with { Revision = wallet.Revision, Quantity = 1, LastDelivery = sequence };
        await ExpectErrorAsync("insufficient_balance", () => service.ExchangeAsync(_account, next, default));
        string nextIntent = await service.PreparePurchaseAsync(_account, prepare, default);
        var topUp = new PurchaseRequest("pack", "editor-" + nextIntent);
        wallet = await service.CreditAsync(_account, topUp, default);
        Check(wallet.Balance == 200 && wallet.LastDelivery == sequence, "repay debt");
        next = next with { Revision = wallet.Revision };
        await ExpectErrorAsync("history_mismatch", () => service.ExchangeAsync(_account, next with { LastDelivery = 0 }, default));
        wallet = await service.ExchangeAsync(_account, next, default);
        Check(wallet.Balance == 190 && wallet.Pending != null, "exchange after top up");
        Check(await service.CompleteDeliveryAsync(_account, ack, default) == wallet, "late ack");
        Console.WriteLine("PASS device restore, stale save, negative balance, top-up and late ack");
        var last = new ClaimRequest(wallet.Pending!.Sequence, sequence, claim.ClaimId);
        await service.ClaimAsync(_account, last, default);
        Wallet settled = await service.CompleteDeliveryAsync(_account, new DeliveryRequest(last.Sequence), default);
        await CheckMultipleExchangeAsync(root, store, service, settled);

        var latest = new WalletService(changed, store, store);
        long before = (await store.ReadAsync(_account, default)).Balance;
        string fresh = await latest.PreparePurchaseAsync(_account, prepare with { Amount = 1000 }, default);
        var newOrder = new PurchaseRequest("pack", "editor-" + fresh);
        Wallet[] results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            Task.Run(() => latest.CreditAsync(_account, newOrder, default))));
        Check(results.All(result => result.Balance == before + 1000), "new amount and concurrent purchase");
        Console.WriteLine("PASS new order at 1000, 8 concurrent submissions credited once");
    }

    private sealed class FixedPurchase(string intentId) : IPurchaseVerifier
    {
        /// <summary>소진된 결제 참조가 다른 주문에 포함돼 돌아오는 상황을 재현한다.</summary>
        public Task<VerifiedPurchase> VerifyAsync(string accountKey, PurchaseRequest request, CancellationToken cancellation)
        {
            return Task.FromResult(new VerifiedPurchase(WalletService.GetKey(request.PurchaseToken), intentId));
        }
    }

    /// <summary>잘못된 묶음과 쓰기 실패는 지갑을 보존하고 같은 거래의 동시 재전송은 한 번만 차감한다.</summary>
    private static async Task CheckMultipleExchangeAsync(string root, EditorShop store, WalletService service, Wallet before)
    {
        var request = new ExchangeRequest("stone", before.Revision, 1, 10, 10, 3, before.LastDelivery);
        foreach (int quantity in new[] { -1, 0, int.MaxValue / 10 + 1 })
        {
            await ExpectErrorAsync("invalid_quantity", () =>
                service.ExchangeAsync(_account, request with { Quantity = quantity }, default));
        }
        await ExpectErrorAsync("offer_changed", () =>
            service.ExchangeAsync(_account, request with { Count = 1000 }, default));
        await ExpectErrorAsync("offer_changed", () =>
            service.ExchangeAsync(_account, request with { ItemId = 2 }, default));
        await ExpectErrorAsync("insufficient_balance", () =>
            service.ExchangeAsync(_account, request with { Quantity = 20 }, default));
        string blocked = Path.Combine(root, "App_Data", "editor-wallet.json.tmp");
        Directory.CreateDirectory(blocked);
        try
        {
            await service.ExchangeAsync(_account, request, default);
            throw new InvalidOperationException("Blocked ledger write was accepted");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Check(await store.ReadAsync(_account, default) == before, "unchanged ledger on failed write");
        }
        finally
        {
            Directory.Delete(blocked);
        }
        Wallet[] replies = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ =>
            Task.Run(() => service.ExchangeAsync(_account, request, default))));
        long sequence = before.Revision + 1;
        Wallet charged = before with { Balance = 160, Revision = sequence, Pending = new ItemDelivery(sequence, 1, 30) };
        Check(replies.All(w => w == charged) && await store.ReadAsync(_account, default) == charged, "one debit and delivery");
        var ack = new DeliveryRequest(sequence);
        await ExpectErrorAsync("delivery_not_claimed", () => service.CompleteDeliveryAsync(_account, ack, default));
        Check(await store.ReadAsync(_account, default) == charged, "early confirmation preserves delivery");
        await ExpectErrorAsync("wallet_changed", () =>
            service.ExchangeAsync(_account, request with { Quantity = 2 }, default));
        var claim = new ClaimRequest(sequence, before.LastDelivery, Guid.NewGuid().ToString("N"));
        await service.ClaimAsync(_account, claim, default);
        Wallet done = await service.CompleteDeliveryAsync(_account, ack, default);
        Check(done == new Wallet(160, sequence + 1, null, sequence), "settled three bundles");
        Check(await service.ExchangeAsync(_account, request, default) == done &&
            await service.CompleteDeliveryAsync(_account, ack, default) == done, "replay after delivery");
        Console.WriteLine("PASS blocked ledger write, 12 concurrent retries, 190 -> 160, one 30-item delivery and replay");
    }

    /// <summary>결제 준비와 거래가 예상한 사유로 거절되었는지 확인한다.</summary>
    private static async Task ExpectErrorAsync(string code, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (ShopException error) when (error.Message == code)
        {
            return;
        }
        throw new InvalidOperationException(code);
    }

    /// <summary>조건이 맞지 않으면 해당 단계에서 실행을 중단한다.</summary>
    private static void Check(bool passed, string name)
    {
        if (!passed)
        {
            throw new InvalidOperationException(name);
        }
    }

    /// <summary>같은 구매가 두 페이지에 겹치며 두 번째 페이지에는 지급 전 회수가 도착한다.</summary>
    private sealed class PlayPages(string paid, string early) : HttpMessageHandler
    {
        /// <summary>외부 요청 없이 토큰 인코딩과 페이지 처리 순서를 확인한다.</summary>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            string query = request.RequestUri!.Query;
            Check(request.Headers.Authorization?.Parameter == "mock" && query.Contains("type=0"), "publisher query");
            bool second = query.Contains("token=next%2Bpage");
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            response.Content = second
                ? JsonContent.Create(new { voidedPurchases = new[] { new { purchaseToken = paid }, new { purchaseToken = early } } })
                : JsonContent.Create(new { voidedPurchases = new[] { new { purchaseToken = paid } },
                    tokenPagination = new { nextPageToken = "next+page" } });
            return Task.FromResult(response);
        }
    }
}

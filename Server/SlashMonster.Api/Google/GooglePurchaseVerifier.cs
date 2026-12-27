using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace SlashMonster.Shop;

/// <summary>서버의 OAuth 설정과 테스트 구매 허용 범위다.</summary>
internal sealed class PlaySettings
{
    public string ClientId { get; init; } = "";
    public string ClientSecret { get; init; } = "";
    public string PublisherServiceAccount { get; init; } = "";
    public bool TestPurchasesOnly { get; init; } = true;
}

/// <summary>Unity가 전달한 구매 토큰으로 Google Play 원본을 조회한다. 소비 처리는 지급 성공 후 Unity가 맡는다.</summary>
internal sealed class GooglePurchaseVerifier(HttpClient http, PublisherAccess publisher, PlaySettings settings) : IPurchaseVerifier
{
    private const string _purchasesUrl = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/com.diplegames.slashmonster/purchases/productsv2/tokens/"; // 다른 앱의 구매는 조회하지 않는다.

    /// <summary>서버가 직접 받은 Google 구매 조회 결과만 지급 판정에 전달한다.</summary>
    public async Task<VerifiedPurchase> VerifyAsync(string accountKey, PurchaseRequest request, CancellationToken cancellation)
    {
        string accessToken = await publisher.GetTokenAsync(cancellation);
        using var query = new HttpRequestMessage(HttpMethod.Get, _purchasesUrl + Uri.EscapeDataString(request.PurchaseToken));
        query.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await http.SendAsync(query, cancellation);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            throw new ShopException(400, "invalid_purchase");
        }
        response.EnsureSuccessStatusCode();

        var purchase = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);
        return ValidatePurchase(purchase, accountKey, request.ProductId, settings.TestPurchasesOnly);
    }

    /// <summary>누락 또는 자료형 오류가 있는 필드는 검증 실패로 처리한다.</summary>
    private static bool MatchesText(JsonElement parent, string key, string expected)
    {
        return parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(key, out var value) &&
            value.ValueKind == JsonValueKind.String && value.ValueEquals(expected);
    }

    /// <summary>완료 상태, 계정, 결제 참조, 상품, 수량, 소비 여부와 테스트 환경을 확인한다.</summary>
    internal static VerifiedPurchase ValidatePurchase(JsonElement purchase, string accountKey, string productId, bool testOnly)
    {
        if (purchase.ValueKind != JsonValueKind.Object)
        {
            throw new ShopException(409, "purchase_not_eligible");
        }
        bool isTest = purchase.TryGetProperty("testPurchaseContext", out var test);
        if (isTest != testOnly || (isTest && test.ValueKind != JsonValueKind.Object) ||
            !purchase.TryGetProperty("purchaseStateContext", out var state) ||
            !MatchesText(state, "purchaseState", "PURCHASED") ||
            !MatchesText(purchase, "obfuscatedExternalAccountId", accountKey) ||
            !purchase.TryGetProperty("obfuscatedExternalProfileId", out var profile) ||
            profile.ValueKind != JsonValueKind.String || !Guid.TryParseExact(profile.GetString(), "N", out var intentId) ||
            !purchase.TryGetProperty("productLineItem", out var items) ||
            items.ValueKind != JsonValueKind.Array || items.GetArrayLength() != 1)
        {
            throw new ShopException(409, "purchase_not_eligible");
        }

        var item = items[0];
        if (!MatchesText(item, "productId", productId) ||
            !item.TryGetProperty("productOfferDetails", out var details) || details.ValueKind != JsonValueKind.Object ||
            !details.TryGetProperty("quantity", out var quantity) || quantity.ValueKind != JsonValueKind.Number ||
            !quantity.TryGetInt32(out int count) || count != 1 ||
            !MatchesText(details, "consumptionState", "CONSUMPTION_STATE_YET_TO_BE_CONSUMED") ||
            (purchase.TryGetProperty("orderId", out var order) && order.ValueKind != JsonValueKind.String))
        {
            throw new ShopException(409, "purchase_mismatch");
        }

        string? orderId = order.ValueKind == JsonValueKind.String ? order.GetString() : null;
        string? orderKey = string.IsNullOrWhiteSpace(orderId) ? null : WalletService.GetKey(orderId);
        return new VerifiedPurchase(orderKey, intentId.ToString("N"));
    }
}

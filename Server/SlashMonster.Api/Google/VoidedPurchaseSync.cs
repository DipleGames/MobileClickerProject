using System.Net.Http.Headers;
using System.Text.Json;

namespace SlashMonster.Shop;

/// <summary>비공개 작업에서 Google Play가 회수한 일회성 결제만 조회한다.</summary>
internal sealed class VoidedPurchaseSync(HttpClient http, IRefundStore store)
{
    private const string _url = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/com.diplegames.slashmonster/purchases/voidedpurchases?type=0&maxResults=1000"; // 단일 수량으로 판매한 일회성 상품의 전액 회수만 처리한다.

    /// <summary>기본 조회 기간 전체를 순회한다. 중단 후 같은 페이지를 읽어도 영수증별로 한 번만 차감된다.</summary>
    internal async Task<int> RunAsync(Func<CancellationToken, Task<string>> getToken, CancellationToken cancellation)
    {
        int count = 0;
        string? next = null;
        var pages = new HashSet<string>();
        do
        {
            string url = next == null ? _url : _url + "&token=" + Uri.EscapeDataString(next);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await getToken(cancellation));
            using var response = await http.SendAsync(request, cancellation);
            response.EnsureSuccessStatusCode();
            JsonElement page = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);
            if (page.TryGetProperty("voidedPurchases", out JsonElement purchases))
            {
                foreach (JsonElement item in purchases.EnumerateArray())
                {
                    string? token = item.GetProperty("purchaseToken").GetString();
                    if (string.IsNullOrWhiteSpace(token))
                    {
                        throw new InvalidDataException();
                    }
                    if (await store.RevokeAsync(WalletService.GetPurchaseKey(token), cancellation))
                    {
                        count++;
                    }
                }
            }

            next = page.TryGetProperty("tokenPagination", out JsonElement pagination) &&
                pagination.TryGetProperty("nextPageToken", out JsonElement value) ? value.GetString() : null;
            if (!string.IsNullOrEmpty(next) && !pages.Add(next))
            {
                throw new InvalidDataException("회수 목록의 다음 페이지가 반복됩니다.");
            }
        }
        while (!string.IsNullOrEmpty(next));
        return count;
    }
}

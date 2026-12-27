using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>프로필을 떠나면 진행 중인 통신을 취소하고 세션을 폐기한다.</summary>
internal sealed class ShopClient : IDisposable
{
    private readonly HttpClient _http; // 로그인한 로비에서만 유지하는 연결이다.
    private string _token; // 요청 헤더에만 전송하는 서버 발급 세션이다.
    private double _refreshAt; // 결제창을 연 사이에 세션이 만료되지 않도록 미리 갱신한다.

    internal bool NeedsRefresh => _token == null || Time.realtimeSinceStartupAsDouble >= _refreshAt;

    /// <summary>다른 주소로 인증 헤더나 구매 정보가 전송되지 않도록 리디렉션을 끈다.</summary>
    internal ShopClient(string address)
    {
        _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(address.TrimEnd('/') + "/shop/"),
            Timeout = TimeSpan.FromSeconds(20)
        };
    }

    /// <summary>선택된 저장 계정과 대조하고 한 시간짜리 기기 세션은 만료 5분 전부터 갱신한다.</summary>
    internal async Task<string> SignInAsync(string playerId, string code)
    {
        _token = null;
        ShopSession session = await SendAsync<ShopSession>("session", new { code });
        if (session.playerId != playerId || string.IsNullOrEmpty(session.token) || string.IsNullOrEmpty(session.accountKey))
        {
            throw new InvalidOperationException("상점 로그인 계정이 일치하지 않습니다.");
        }
        _token = session.token;
#if UNITY_EDITOR
        _refreshAt = double.PositiveInfinity;
#else
        _refreshAt = Time.realtimeSinceStartupAsDouble + 55 * 60;
#endif
        return session.accountKey;
    }

    /// <summary>누락된 목록이나 잘못된 단가가 화면과 결제 초기화로 넘어가지 않도록 확인한다.</summary>
    internal async Task<ShopCatalog> GetCatalogAsync()
    {
        ShopCatalog catalog = await SendAsync<ShopCatalog>("catalog");
        if (catalog.products == null || catalog.products.Length == 0 || catalog.offers == null || catalog.offers.Length == 0 ||
            Array.Exists(catalog.products, pack => pack == null || string.IsNullOrWhiteSpace(pack.id) || pack.amount <= 0) ||
            Array.Exists(catalog.offers, offer => offer == null || string.IsNullOrWhiteSpace(offer.id) ||
                offer.count <= 0 || offer.cost <= 0 || !ItemCatalog.TryGetItem(offer.itemId, out _)))
        {
            throw new InvalidOperationException("상점 상품 정보를 확인할 수 없습니다.");
        }
        return catalog;
    }

    /// <summary>잔액과 미수령 교환을 함께 조회한다.</summary>
    internal Task<DiamondWallet> GetWalletAsync()
    {
        return SendAsync<DiamondWallet>("wallet");
    }

    /// <summary>사용자가 확인한 수량을 서버 상품표와 대조하고 결제에 연결할 참조를 받는다.</summary>
    internal async Task<string> PreparePurchaseAsync(DiamondPack pack)
    {
        PurchasePreparation result = await SendAsync<PurchasePreparation>("purchases/prepare", new
        {
            productId = pack.id,
            pack.amount,
#if UNITY_EDITOR
            pack.previewPrice,
#endif
        });
        if (!Guid.TryParseExact(result.intentId, "N", out _))
        {
            throw new InvalidOperationException("결제 준비 정보를 확인할 수 없습니다.");
        }
        return result.intentId;
    }

    /// <summary>서버에서 지급을 기록한 지갑을 받기 전에는 스토어 주문을 확정하지 않는다.</summary>
    internal async Task<DiamondWallet> SubmitPurchaseAsync(string productId, string purchaseToken)
    {
        DiamondWallet wallet = await SendAsync<DiamondWallet>("purchases", new { productId, purchaseToken });
        if (wallet.revision < 1)
        {
            throw new InvalidOperationException("충전 기록을 확인할 수 없습니다.");
        }
        return wallet;
    }

    /// <summary>묶음 조건과 수량, 이전 수령 번호를 보내 오래된 진행의 교환을 차단한다.</summary>
    internal Task<DiamondWallet> ExchangeAsync(ItemOffer offer, long revision, int quantity, long lastDelivery)
    {
        return SendAsync<DiamondWallet>("exchanges", new
        {
            offerId = offer.id, revision, offer.itemId, offer.count, offer.cost, quantity, lastDelivery
        });
    }

    /// <summary>동시에 여러 기기가 지급하지 않도록 쓰기 직전에 수령 권한을 요청한다.</summary>
    internal Task<DiamondWallet> ClaimAsync(long sequence, long lastDelivery, string claimId)
    {
        return SendAsync<DiamondWallet>("deliveries/claim", new { sequence, lastDelivery, claimId });
    }

    /// <summary>인벤토리 저장을 마친 교환 번호만 서버에 알린다.</summary>
    internal Task<DiamondWallet> CompleteDeliveryAsync(long sequence)
    {
        return SendAsync<DiamondWallet>("deliveries", new { sequence });
    }

    /// <summary>만료된 세션과 상품 변경, 다른 기기의 수령을 구분하고 거래 원문은 로그에 남기지 않는다.</summary>
    private async Task<T> SendAsync<T>(string path, object body = null) where T : class
    {
        using var request = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, path);
        if (_token != null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        }
        if (body != null)
        {
            request.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
        }

        using HttpResponseMessage response = await _http.SendAsync(request);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && request.Headers.Authorization?.Parameter == _token)
        {
            _token = null;
        }
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            string error = await response.Content.ReadAsStringAsync();
            string code = Newtonsoft.Json.Linq.JObject.Parse(error)["code"]?.ToString();
            if (code == "offer_changed" && (path == "exchanges" || path == "purchases/prepare"))
            {
                throw new OfferChangedException();
            }
            if (path == "deliveries/claim" && code == "claimed_elsewhere")
            {
                throw new DeliveryClaimedException();
            }
        }
        response.EnsureSuccessStatusCode();
        string json = await response.Content.ReadAsStringAsync();
        return JsonUtility.FromJson<T>(json) ?? throw new InvalidOperationException("상점 응답을 읽지 못했습니다.");
    }

    /// <summary>계정 변경이나 씬 종료로 더 이상 사용할 수 없는 세션을 정리한다.</summary>
    public void Dispose()
    {
        _token = null;
        _http.Dispose();
    }
}

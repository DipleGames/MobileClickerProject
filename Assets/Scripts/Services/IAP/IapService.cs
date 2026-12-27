using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>상품과 구매 내역이 모두 준비된 뒤에만 새 결제를 허용한다.</summary>
public enum IapState
{
    Inactive,
    Connecting,
    FetchingProducts,
    FetchingPurchases,
    Ready,
    Disconnected,
    InitializationFailed,
    ProductFetchFailed,
    PurchaseFetchFailed
}

/// <summary>메인 스레드에서 명시적으로 시작하는 앱 공용 Unity IAP 서비스다.</summary>
public static class IapService
{
    private static readonly Dictionary<string, ProductDefinition> _catalog = new(); // 이번 세션에서 처리할 상품 정의다.
    private static readonly Dictionary<string, Product> _products = new(); // 가장 최근에 조회된 상품과 가격이다.
    private static readonly HashSet<string> _owned = new(); // 이미 확정된 비소모성 상품의 재구매를 막는다.
    private static readonly HashSet<string> _deferred = new(); // 스토어 결제 승인 대기 중인 상품이다.
    private static StoreController _store; // Unity IAP의 기본 스토어다.
    private static IapOrderProcessor _orders; // 거래별 지급과 확정 상태를 관리한다.
    private static Func<PendingOrder, Task<bool>> _deliverAsync; // 초기화 재시도에도 같은 지급 처리기를 사용한다.
    private static string _requestedProductId; // 구매 창이 열린 동안 추가 입력을 차단한다.
    private static int _connectionRequest; // 종료되거나 교체된 연결 요청의 완료를 무시한다.
    private static double _requestDeadline; // 구매 창의 결과 콜백이 누락되었을 때 재조회할 시각이다.
    private static double _fetchDeadline; // 연결이나 조회 콜백을 무한정 기다리지 않는다.

    public static IapState State { get; private set; } // 현재 스토어 준비 단계다.
    public static bool IsPurchasing => _requestedProductId != null;
    public static event Action<IapState> StateChanged; // 연결 및 조회 상태의 변경을 알린다.
    public static event Action<string, IapPurchaseStatus> PurchaseFinished; // 구매 또는 후속 처리 결과를 상품별로 알린다.
    public static event Action<IReadOnlyList<ConfirmedOrder>> PurchasesFetched; // 기존 권한을 대조할 확정 내역이다.

    /// <summary>상품과 지급 처리기를 등록하고 스토어 연결을 시작한다. 지급 처리기는 계정과 영수증 검증 후 거래 ID별 지급을 영구 저장했거나 이미 저장한 경우에만 true를 반환한다.</summary>
    public static bool TryInitialize(IEnumerable<ProductDefinition> definitions, Func<PendingOrder, Task<bool>> deliverAsync)
    {
        if (State != IapState.Inactive || definitions == null || deliverAsync == null)
        {
            return false;
        }

        var storeIds = new HashSet<string>();
        foreach (ProductDefinition definition in definitions)
        {
            if (definition == null || !definition.enabled || string.IsNullOrWhiteSpace(definition.id) ||
                string.IsNullOrWhiteSpace(definition.storeSpecificId) || definition.catalogListingId != definition.id ||
                (definition.type != ProductType.Consumable && definition.type != ProductType.NonConsumable) ||
                !storeIds.Add(definition.storeSpecificId) || !_catalog.TryAdd(definition.id, definition))
            {
                _catalog.Clear();
                return false;
            }
        }
        if (_catalog.Count == 0)
        {
            return false;
        }

        _deliverAsync = deliverAsync;
        Application.quitting += Shutdown;
        return TryRefresh();
    }

    /// <summary>초기화 실패와 연결 해제 후 다시 연결하거나 상품과 주문을 재조회한다.</summary>
    public static bool TryRefresh()
    {
        if (_deliverAsync == null || IsPurchasing || State == IapState.Connecting ||
            State == IapState.FetchingProducts || State == IapState.FetchingPurchases)
        {
            return false;
        }

        _ = ConnectStoreAsync(++_connectionRequest);
        return true;
    }

    /// <summary>서비스 초기화 후 확정 요청을 주문 처리기에 연결하고 상품 조회를 시작한다.</summary>
    private static async Task ConnectStoreAsync(int request)
    {
        SetState(IapState.Connecting);
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }
            if (request != _connectionRequest)
            {
                return;
            }

            if (_store == null)
            {
                _store = UnityIAPServices.StoreController();
                _orders = new IapOrderProcessor(_store.ConfirmPurchase, _deliverAsync, HandleOrderResult);
                SubscribeStoreEvents();
            }

            if (_store.GetConnectionState() == ConnectionState.Connected)
            {
                HandleStoreConnected();
            }
            else
            {
                await _store.Connect();
            }
        }
        catch (Exception exception)
        {
            if (request == _connectionRequest)
            {
                Debug.LogWarning($"인앱결제 초기화 실패 ({exception.GetType().Name})");
                SetState(IapState.InitializationFailed);
            }
        }
    }

    /// <summary>상품과 구매 콜백을 연결 전에 한 번만 등록한다.</summary>
    private static void SubscribeStoreEvents()
    {
        _store.OnStoreConnected += HandleStoreConnected;
        _store.OnStoreDisconnected += HandleStoreDisconnected;
        _store.OnProductsFetched += HandleProductsFetched;
        _store.OnProductsFetchFailed += HandleProductsFetchFailed;
        _store.OnPurchasesFetched += HandlePurchasesFetched;
        _store.OnPurchasesFetchFailed += HandlePurchasesFetchFailed;
        _store.OnPurchaseFailed += HandlePurchaseFailed;
        _store.OnPurchaseDeferred += HandlePurchaseDeferred;
        _store.OnPurchaseConfirmed += _orders.HandlePurchaseConfirmed;
        _store.OnPurchasePending += HandlePurchasePending;
    }

    /// <summary>연결 후 등록한 상품만 조회한다.</summary>
    private static void HandleStoreConnected()
    {
        if (State != IapState.Connecting && State != IapState.Disconnected)
        {
            return;
        }

        _products.Clear();
        SetState(IapState.FetchingProducts);
        _store.FetchProductsWithNoRetries(new List<ProductDefinition>(_catalog.Values));
    }

    /// <summary>연결이 끊긴 동안 구매를 차단하고 재접속 후 미완료 주문을 대조한다.</summary>
    private static void HandleStoreDisconnected(StoreConnectionFailureDescription failure)
    {
        _requestedProductId = null;
        _orders.HandleStoreDisconnected();
        SetState(IapState.Disconnected);
    }

    /// <summary>응답에서 등록한 유형과 일치하는 상품만 남기고 기존 구매를 조회한다.</summary>
    private static void HandleProductsFetched(List<Product> products)
    {
        if (State != IapState.FetchingProducts)
        {
            return;
        }

        foreach (Product product in products)
        {
            if (_catalog.TryGetValue(product.uSku, out ProductDefinition definition) && product.type == definition.type)
            {
                _products[product.uSku] = product;
            }
        }
        if (_products.Count == 0)
        {
            SetState(IapState.ProductFetchFailed);
            return;
        }

        _owned.Clear();
        _deferred.Clear();
        _orders.PrepareRetry();
        SetState(IapState.FetchingPurchases);
        _store.FetchPurchases();
    }

    /// <summary>일부 상품 성공 뒤 누락 목록이 별도로 와도 성공한 상품의 조회 흐름을 유지한다.</summary>
    private static void HandleProductsFetchFailed(ProductFetchFailed failure)
    {
        if (State == IapState.FetchingProducts)
        {
            SetState(IapState.ProductFetchFailed);
        }
    }

    /// <summary>스토어가 돌려준 확정 주문과 승인 대기를 구분하고 자동 콜백에서 빠진 미확정 거래도 처리한다.</summary>
    private static void HandlePurchasesFetched(Orders purchases)
    {
        if (State != IapState.FetchingPurchases)
        {
            return;
        }

        foreach (ConfirmedOrder order in purchases.ConfirmedOrders)
        {
            RecordOwnership(GetProductId(order));
        }
        foreach (DeferredOrder order in purchases.DeferredOrders)
        {
            _deferred.Add(GetProductId(order));
        }
        foreach (PendingOrder order in purchases.PendingOrders)
        {
            HandlePurchasePending(order);
        }

        SetState(IapState.Ready);
        PurchasesFetched?.Invoke(purchases.ConfirmedOrders);
    }

    /// <summary>기존 구매를 확인하지 못하면 새 구매를 보류한다.</summary>
    private static void HandlePurchasesFetchFailed(PurchasesFetchFailureDescription failure)
    {
        if (State == IapState.FetchingPurchases)
        {
            SetState(IapState.PurchaseFetchFailed);
        }
    }

    /// <summary>결제 직전에 스토어 가격과 미완료 주문을 다시 조회하고 같은 연결의 결과만 사용한다.</summary>
    internal static async Task<string> RefreshPriceAsync(string productId)
    {
        if (!CanPurchase(productId) || !TryRefresh())
        {
            return null;
        }
        int request = _connectionRequest;
        double deadline = Time.realtimeSinceStartupAsDouble + 20;
        while (request == _connectionRequest && Time.realtimeSinceStartupAsDouble < deadline &&
            (State == IapState.Connecting || State == IapState.FetchingProducts || State == IapState.FetchingPurchases))
        {
            await Task.Delay(50);
        }
        return request == _connectionRequest && CanPurchase(productId) && TryGetPrice(productId, out string price)
            ? price : null;
    }

    /// <summary>최근 조회한 상품에서 스토어가 통화 기호까지 적용한 가격을 읽는다.</summary>
    public static bool TryGetPrice(string productId, out string price)
    {
        price = null;
        if (State != IapState.Ready || string.IsNullOrEmpty(productId) || !_products.TryGetValue(productId, out Product product))
        {
            return false;
        }

        price = product.metadata?.localizedPriceString;
        return !string.IsNullOrWhiteSpace(price);
    }

    /// <summary>현재 구매 가능한 상품인지 스토어 상태와 미완료 거래 및 기존 소유 여부로 판단한다.</summary>
    public static bool CanPurchase(string productId)
    {
        return !IsPurchasing && TryGetPrice(productId, out _) && _products[productId].availableToPurchase &&
            !_owned.Contains(productId) && !_deferred.Contains(productId) && !_orders.HasPendingOrder(productId) &&
            _store.GetConnectionState() == ConnectionState.Connected;
    }

    /// <summary>복귀 직후 구매 콜백이 먼저 도착할 시간을 주고 별도 승인 대기 주문이 있는지 알린다.</summary>
    internal static bool HandleResume()
    {
        if (IsPurchasing)
        {
            _requestDeadline = Time.realtimeSinceStartupAsDouble + 5;
        }
        return _deferred.Count > 0;
    }

    /// <summary>응답이 없는 연결이나 조회를 실패로 전환하고 구매창 응답 유실 시 주문 재조회를 요청한다.</summary>
    internal static bool TryReleaseLostRequest(double now)
    {
        if (now >= _fetchDeadline)
        {
            if (State == IapState.Connecting)
            {
                _connectionRequest++;
                SetState(IapState.InitializationFailed);
            }
            else if (State == IapState.FetchingProducts)
            {
                SetState(IapState.ProductFetchFailed);
            }
            else if (State == IapState.FetchingPurchases)
            {
                SetState(IapState.PurchaseFetchFailed);
            }
        }
        if (!IsPurchasing || now < _requestDeadline)
        {
            return false;
        }
        _requestedProductId = null;
        return true;
    }

    /// <summary>서버 계정 키와 이번 구매에 발급된 프로필 참조를 Play 주문에 함께 연결한다.</summary>
    public static bool TryPurchase(string productId, string accountKey, string intentId)
    {
        if (!CanPurchase(productId) || string.IsNullOrWhiteSpace(accountKey) || accountKey.Length > 64 ||
            !Guid.TryParseExact(intentId, "N", out _) || _store.GooglePlayStoreExtendedService == null)
        {
            return false;
        }

        _requestedProductId = productId;
        _requestDeadline = Time.realtimeSinceStartupAsDouble + 180;
        try
        {
            _store.GooglePlayStoreExtendedService.SetObfuscatedAccountId(accountKey);
            _store.GooglePlayStoreExtendedService.SetObfuscatedProfileId(intentId);
            _store.PurchaseProduct(_products[productId]);
            return true;
        }
        catch (Exception exception)
        {
            _requestedProductId = null;
            Debug.LogWarning($"인앱결제 요청 실패 ({exception.GetType().Name})");
            return false;
        }
    }

    /// <summary>결제가 끝난 단일 상품 주문만 지급 처리기로 보낸다. 모르는 거래는 확정하지 않는다.</summary>
    private static void HandlePurchasePending(PendingOrder order)
    {
        string productId = GetProductId(order);
        ReleasePurchaseRequest(productId);
        if (string.IsNullOrEmpty(productId) || string.IsNullOrWhiteSpace(order.Info?.TransactionID) ||
            !_catalog.TryGetValue(productId, out ProductDefinition definition) ||
            order.CartOrdered.Items()[0].Product.type != definition.type || order.CartOrdered.Items()[0].Quantity < 1)
        {
            PurchaseFinished?.Invoke(productId, IapPurchaseStatus.DeliveryFailed);
            return;
        }

        _deferred.Remove(productId);
        _ = _orders.ProcessOrderAsync(order, productId);
    }

    /// <summary>스토어 승인이 보류된 경우 지급하지 않고 구매 창의 입력 잠금을 해제한다.</summary>
    private static void HandlePurchaseDeferred(DeferredOrder order)
    {
        string productId = GetProductId(order);
        ReleasePurchaseRequest(productId);
        _deferred.Add(productId);
        PurchaseFinished?.Invoke(productId, IapPurchaseStatus.Deferred);
    }

    /// <summary>사용자 취소와 결제 오류를 구분하고 결제를 다시 요청할 수 있게 한다.</summary>
    private static void HandlePurchaseFailed(FailedOrder order)
    {
        string productId = GetProductId(order);
        if (string.IsNullOrEmpty(productId) || !_catalog.ContainsKey(productId))
        {
            productId = _requestedProductId;
        }
        ReleasePurchaseRequest(productId);
        _deferred.Remove(productId);
        IapPurchaseStatus status = order.FailureReason == PurchaseFailureReason.UserCancelled
            ? IapPurchaseStatus.Cancelled : IapPurchaseStatus.Failed;
        PurchaseFinished?.Invoke(productId, status);
    }

    /// <summary>단일 상품 주문의 공용 상품 ID를 읽는다.</summary>
    private static string GetProductId(Order order)
    {
        IReadOnlyList<CartItem> items = order.CartOrdered?.Items();
        return items?.Count == 1 ? items[0].Product?.uSku : null;
    }

    /// <summary>다른 상품의 과거 주문이 도착해도 현재 구매 창의 잠금은 유지한다.</summary>
    private static void ReleasePurchaseRequest(string productId)
    {
        if (productId == _requestedProductId)
        {
            _requestedProductId = null;
        }
    }

    /// <summary>확정된 비소모성 상품의 재구매를 막은 뒤 처리 결과를 전달한다.</summary>
    private static void HandleOrderResult(string productId, IapPurchaseStatus status)
    {
        if (status == IapPurchaseStatus.Confirmed)
        {
            RecordOwnership(productId);
        }
        PurchaseFinished?.Invoke(productId, status);
    }

    /// <summary>스토어에서 확인한 비소모성 상품만 소유 목록에 추가한다.</summary>
    private static void RecordOwnership(string productId)
    {
        if (!string.IsNullOrEmpty(productId) && _catalog.TryGetValue(productId, out ProductDefinition definition) &&
            definition.type == ProductType.NonConsumable)
        {
            _owned.Add(productId);
        }
    }

    /// <summary>준비 단계마다 콜백 대기 시간을 갱신하고 구독자에게 알린다.</summary>
    private static void SetState(IapState state)
    {
        _fetchDeadline = Time.realtimeSinceStartupAsDouble + 30;
        State = state;
        StateChanged?.Invoke(state);
    }

    /// <summary>스토어 콜백과 지급 처리기를 해제한다. 도메인 재로드가 꺼진 에디터에서도 이전 실행을 정리한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Shutdown()
    {
        _connectionRequest++;
        Application.quitting -= Shutdown;
        if (_store != null)
        {
            _orders.Stop();
            _store.OnStoreConnected -= HandleStoreConnected;
            _store.OnStoreDisconnected -= HandleStoreDisconnected;
            _store.OnProductsFetched -= HandleProductsFetched;
            _store.OnProductsFetchFailed -= HandleProductsFetchFailed;
            _store.OnPurchasesFetched -= HandlePurchasesFetched;
            _store.OnPurchasesFetchFailed -= HandlePurchasesFetchFailed;
            _store.OnPurchaseFailed -= HandlePurchaseFailed;
            _store.OnPurchaseDeferred -= HandlePurchaseDeferred;
            _store.OnPurchaseConfirmed -= _orders.HandlePurchaseConfirmed;
            _store.OnPurchasePending -= HandlePurchasePending;
        }

        _store = null;
        _orders = null;
        _deliverAsync = null;
        _requestedProductId = null;
        _products.Clear();
        _catalog.Clear();
        _owned.Clear();
        _deferred.Clear();
        State = IapState.Inactive;
        StateChanged = null;
        PurchaseFinished = null;
        PurchasesFetched = null;
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>선택된 로비 프로필 하나에 상점 조회, 충전 및 아이템 교환을 연결한다.</summary>
internal sealed class DiamondShop : IDisposable
{
    private readonly ShopClient _client; // 로비를 떠나면 폐기할 상점 세션이다.
    private readonly DiamondShopView _view; // 잔액과 상품을 표시한다.
    private readonly Func<bool> _profileReady; // 저장본 재선택 및 전투 진입 중 지급을 막는다.
    private ShopCatalog _catalog; // 서버에서 확인한 판매 상품이다.
    private DiamondWallet _wallet; // 현재 세션에서 가장 최근에 받은 지갑이다.
    private string _accountKey; // 결제 시작 시 스토어 주문과 플레이어를 연결한다.
    private string _requestedPack; // 복원된 주문과 이번에 직접 구매한 상품을 구분한다.
    private string _message; // 창을 닫았다 다시 열어도 유지할 최근 결과다.
    private bool _busy; // 잔액 재조회와 교환 중 중복 입력을 막는다.
    private bool _refreshOnIdle; // 거래 중 다시 연 상점은 완료 후에 최신 목록을 요청한다.
    private bool _refreshing; // 로비에서 이미 시작한 상품 조회는 공유한다.
    private bool _disposed; // 이전 로비의 응답과 이벤트를 무시한다.
    private int _payments; // 재접속 시 미확정 구매 여러 건이 동시에 복원될 수 있다.
    private readonly ShopRecovery _recovery = new(); // 재조회 간격과 최대 시도 횟수를 관리한다.
    private string _deliveryNotice; // 저장 동기화를 기다리는 동안 추가 교환을 막는 이유다.

    internal string PlayerId { get; }
    private bool IsCurrent => !_disposed && _view != null && _profileReady() && ShopAccount.GetPlayerId() == PlayerId;
    private bool IsBusy => _busy || _payments > 0 || IapService.IsPurchasing;

    /// <summary>현재 프로필에 결제 상태와 결과를 연결한다.</summary>
    internal DiamondShop(string address, string playerId, DiamondShopView view, Func<bool> profileReady)
    {
        PlayerId = playerId;
        _client = new ShopClient(address);
        _view = view;
        _profileReady = profileReady;
        _view.SetShop(this);
        IapService.StateChanged += HandleStoreStateChanged;
        IapService.PurchaseFinished += HandlePurchaseFinished;
    }

    /// <summary>로비 조회가 진행 중이면 공유하고 거래 중이면 종료 직후 한 번만 다시 조회한다.</summary>
    internal void RefreshOnOpen()
    {
        if (!_refreshing)
        {
            _refreshOnIdle = IsBusy;
            RequestRefresh();
        }
    }

    /// <summary>첫 로그인과 수동 새로고침은 이전 복구 예약을 지우고 새로 조회한다.</summary>
    internal void RequestRefresh()
    {
        if (IsCurrent && !IsBusy)
        {
            _recovery.Reset();
            BeginRefresh();
        }
    }

    /// <summary>상품 조회를 공유하고 거래는 자동으로 재시도하지 않는다.</summary>
    private void BeginRefresh()
    {
        _refreshOnIdle = false;
        _refreshing = true;
        _catalog = null;
        _deliveryNotice = null;
        _ = RunAsync(RefreshAsync, "상점 연결 중");
    }

    /// <summary>대기 중인 주문이나 연결 오류가 있을 때만 재조회를 예약한다.</summary>
    private void ScheduleRefresh(string reason)
    {
        bool scheduled = _recovery.Schedule(Time.realtimeSinceStartupAsDouble);
        _message = reason + (scheduled ? " · 재확인 예정" : " · 새로고침 필요");
    }

    /// <summary>결제창 복귀 시 콜백을 기다리고 승인 대기 상품은 스토어에서 다시 확인한다.</summary>
    internal void HandleResume()
    {
        if (IapService.HandleResume() || _deliveryNotice != null || _catalog == null)
        {
            if (IsCurrent && !IsBusy)
            {
                RequestRefresh();
            }
        }
    }

    /// <summary>로비에서 예약된 재조회와 결제창 복귀를 처리한다.</summary>
    internal void CheckRecovery()
    {
        if (_disposed || _busy || _payments != 0)
        {
            return;
        }
        double now = Time.realtimeSinceStartupAsDouble;
        if (IapService.TryReleaseLostRequest(now))
        {
            _requestedPack = null;
            RequestRefresh();
            return;
        }
        if (_refreshOnIdle && !IapService.IsPurchasing)
        {
            RequestRefresh();
        }
        else if (!IapService.IsPurchasing && _recovery.TryBegin(now) && IsCurrent)
        {
            BeginRefresh();
        }
    }

    /// <summary>유효한 세션을 재사용해 상품, 지갑과 미확정 주문을 복원한다.</summary>
    private async Task RefreshAsync()
    {
#if UNITY_EDITOR
        if (!await EditorShopServer.EnsureReadyAsync())
        {
            ScheduleRefresh("로컬 서버 연결 실패");
            return;
        }
#endif
        if (_client.NeedsRefresh)
        {
            string code = await ShopAccount.RequestCodeAsync();
            if (!IsCurrent)
            {
                return;
            }
            _accountKey = await _client.SignInAsync(PlayerId, code);
        }
        ShopCatalog catalog = await _client.GetCatalogAsync();
        DiamondWallet wallet = await _client.GetWalletAsync();
        if (!IsCurrent)
        {
            return;
        }

        _catalog = catalog;
        _message = "상품을 선택해 주세요";
        await ApplyWalletAsync(wallet);
        if (!IsCurrent)
        {
            return;
        }

#if UNITY_EDITOR
        if (_deliveryNotice == null)
        {
            _message = "모의 결제 · 실제 청구 없음";
        }
#else
        if (IapService.State == IapState.Inactive)
        {
            var products = new List<ProductDefinition>();
            foreach (DiamondPack pack in catalog.products)
            {
                products.Add(new ProductDefinition(pack.id, ProductType.Consumable));
            }
            if (!IapService.TryInitialize(products, DeliverPurchaseAsync))
            {
                _message = "결제 상품을 확인해 주세요";
            }
        }
        else
        {
            IapService.TryRefresh();
        }
#endif
    }

    /// <summary>지갑과 저장본을 대조하고 구버전에서 이미 저장한 교환은 선점만 보충한 뒤 완료한다.</summary>
    private async Task ApplyWalletAsync(DiamondWallet wallet)
    {
        if (!IsCurrent)
        {
            return;
        }
        if (_wallet == null || wallet.revision >= _wallet.revision)
        {
            _wallet = wallet;
        }
        wallet = _wallet;
        _deliveryNotice = null;
        if (!ShopDelivery.TryReadSequence(out long previous))
        {
            WaitForDelivery("저장본 읽기 실패");
            return;
        }

        long sequence = wallet.pending?.sequence ?? 0;
        DeliveryStep step = ShopRecovery.GetStep(previous, wallet.lastDelivery, sequence, wallet.revision);
        if (step == DeliveryStep.WaitForSync)
        {
            _deliveryNotice = "이전 기기의 최신 저장을 동기화해 주세요";
            return;
        }
        if (step == DeliveryStep.Ready)
        {
            return;
        }
        if (!ShopDelivery.CanSynchronize())
        {
            WaitForDelivery("클라우드 동기화 필요");
            return;
        }

        if (step == DeliveryStep.Claim || string.IsNullOrEmpty(wallet.claimHash))
        {
            try
            {
                long history = step == DeliveryStep.Confirm ? wallet.lastDelivery : previous;
                DiamondWallet claimed = await _client.ClaimAsync(sequence, history, ShopDelivery.GetClaimId());
                if (!IsCurrent)
                {
                    return;
                }
                if (string.IsNullOrEmpty(claimed.claimHash) || claimed.pending?.sequence != sequence ||
                    claimed.pending.itemId != wallet.pending.itemId || claimed.pending.count != wallet.pending.count ||
                    claimed.lastDelivery != wallet.lastDelivery || !ShopDelivery.CanSynchronize() ||
                    (step == DeliveryStep.Claim && !ShopDelivery.TryReceive(SaveManager.Instance, claimed.pending, previous)))
                {
                    WaitForDelivery("아이템 저장 대기");
                    return;
                }
            }
            catch (DeliveryClaimedException)
            {
                _deliveryNotice = "이전 기기에서 수령 후 동기화해 주세요";
                return;
            }
        }

        for (int i = 0; i < 20 && IsCurrent && SaveManager.Instance.CloudSaveService.IsWriting; i++)
        {
            await Task.Delay(200);
        }
        if (!IsCurrent)
        {
            return;
        }
        if (!ShopDelivery.IsRecorded(sequence))
        {
            WaitForDelivery("아이템 동기화 대기");
            return;
        }

        DiamondWallet saved = await _client.CompleteDeliveryAsync(sequence);
        if (IsCurrent && saved.revision >= _wallet.revision)
        {
            _wallet = saved;
        }
        if (IsCurrent && (_wallet.lastDelivery != sequence || _wallet.pending?.sequence > 0))
        {
            WaitForDelivery("수령 기록 확인 중");
        }
    }

    /// <summary>수령 완료 전에는 다음 교환을 보류하고 현재 상태를 다시 확인한다.</summary>
    private void WaitForDelivery(string reason)
    {
        ScheduleRefresh(reason);
        _deliveryNotice = _message;
    }

    /// <summary>서버가 지급량을 보관한 뒤 같은 상점에서만 결제창을 연다.</summary>
    private void RequestPurchase(DiamondPack pack, string price)
    {
        if (!PrepareTrade())
        {
            return;
        }
        _recovery.Reset();
        int version = _view.OpenVersion;
        _ = RunAsync(async () =>
        {
#if !UNITY_EDITOR
            string refreshedPrice = await IapService.RefreshPriceAsync(pack.id);
            if (!IsCurrent || version != _view.OpenVersion || _payments != 0 || refreshedPrice == null)
            {
                _message = "결제 정보를 다시 확인해 주세요";
                return;
            }
            if (refreshedPrice != price)
            {
                throw new OfferChangedException();
            }
#endif
            string intentId = await _client.PreparePurchaseAsync(pack);
            if (!IsCurrent || version != _view.OpenVersion || _payments != 0)
            {
                _message = "상품을 다시 선택해 주세요";
                return;
            }
#if UNITY_EDITOR
            string token = "editor-" + intentId;
            DiamondWallet result = await _client.SubmitPurchaseAsync(pack.id, token);
            await ApplyWalletAsync(result);
            if (IsCurrent)
            {
                _message = "모의 충전 완료";
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
            }
#else
            if (!IapService.TryGetPrice(pack.id, out string currentPrice) || currentPrice != price)
            {
                throw new OfferChangedException();
            }
            _requestedPack = pack.id;
            _message = "결제 진행 중";
            if (!IapService.TryPurchase(pack.id, _accountKey, intentId))
            {
                _requestedPack = null;
                _message = "결제를 시작할 수 없습니다";
            }
#endif
        }, "상품 정보 확인 중");
    }

    /// <summary>서버 지급 확인 후 확정을 허용하고 다른 기기의 새 교환이 있으면 수령 이력을 재조회한다.</summary>
    private async Task<bool> DeliverPurchaseAsync(PendingOrder order)
    {
        if (!IsCurrent || order.Info.Google == null || order.CartOrdered.Items()[0].Quantity != 1)
        {
            return false;
        }

        _payments++;
        try
        {
            UpdateDisplay();
            string id = order.CartOrdered.Items()[0].Product.uSku;
            DiamondWallet result = await _client.SubmitPurchaseAsync(id, order.Info.Google.PurchaseToken);
            if (!IsCurrent)
            {
                return false;
            }
            if (_wallet == null || result.revision >= _wallet.revision)
            {
                bool needsReview = _wallet == null || result.lastDelivery != _wallet.lastDelivery ||
                    result.pending?.sequence > 0;
                _wallet = result;
                if (needsReview && !_busy)
                {
                    ScheduleRefresh("수령 기록 확인");
                }
            }
            return true;
        }
        finally
        {
            _payments--;
            UpdateDisplay();
        }
    }

    /// <summary>세션이 만료될 때는 목록만 갱신하고 결제와 교환은 사용자가 다시 선택하게 한다.</summary>
    private bool PrepareTrade()
    {
        if (!CanTrade())
        {
            return false;
        }
        if (_client.NeedsRefresh)
        {
            RequestRefresh();
            return false;
        }
        return true;
    }

    /// <summary>잔액과 인벤토리 여유가 있으면 구매 가능한 묶음 수를 확인창에 전달한다.</summary>
    private void ShowExchangeDialog(ItemConfig item, ItemOffer offer)
    {
        if (!PrepareTrade())
        {
            return;
        }
        if (_wallet.balance < offer.cost)
        {
            _message = $"다이아가 {offer.cost - _wallet.balance:N0}개 부족합니다";
            UpdateDisplay();
            return;
        }
        int limit = ShopDelivery.GetMaxQuantity(offer, _wallet.balance);
        if (limit == 0)
        {
            _message = "보유 한도와 저장 상태를 확인해 주세요";
            UpdateDisplay();
            return;
        }

        long revision = _wallet.revision;
        _view.ShowExchangeDialog(item, offer, _wallet.balance, limit,
            quantity => RequestExchange(offer, revision, quantity));
    }

    /// <summary>지갑, 수령 이력과 보유 한도를 확인한 뒤 저장까지 끝난 거래에만 완료음을 재생한다.</summary>
    private void RequestExchange(ItemOffer offer, long revision, int quantity)
    {
        if (!PrepareTrade())
        {
            return;
        }
        if (!ShopDelivery.CanSynchronize() || !ShopDelivery.TryReadSequence(out long previous) ||
            ShopRecovery.GetStep(previous, _wallet.lastDelivery, 0, _wallet.revision) != DeliveryStep.Ready)
        {
            _message = "저장 동기화 후 다시 시도해 주세요";
            UpdateDisplay();
            return;
        }
        if (_wallet.revision != revision || quantity < 1 || quantity > ShopDelivery.GetMaxQuantity(offer, _wallet.balance))
        {
            _message = "잔액과 보유 한도를 다시 확인해 주세요";
            UpdateDisplay();
            return;
        }

        _ = RunAsync(async () =>
        {
            _recovery.Reset();
            DiamondWallet result = await _client.ExchangeAsync(offer, revision, quantity, previous);
            await ApplyWalletAsync(result);
            if (IsCurrent && _deliveryNotice == null && _wallet.lastDelivery == revision + 1)
            {
                _message = "아이템 구매 완료";
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
            }
        }, "아이템 교환 중");
    }

    /// <summary>변경된 상품은 다시 선택하도록 안내하고 불명확한 거래는 재조회만 예약한다.</summary>
    private async Task RunAsync(Func<Task> action, string message)
    {
        _busy = true;
        _message = message;
        UpdateDisplay();
        try
        {
            await action();
        }
        catch (OfferChangedException)
        {
            if (IsCurrent)
            {
                _catalog = null;
                _message = "상품 정보가 변경되었습니다";
                _refreshOnIdle = true;
                _view.ShowOfferChanged();
            }
        }
        catch (Exception exception)
        {
            if (IsCurrent)
            {
                Debug.LogWarning($"다이아 상점 처리 보류 ({exception.GetType().Name})");
                _catalog = null;
                ScheduleRefresh("상점 처리 보류");
            }
        }
        finally
        {
            _refreshing = false;
            _busy = false;
            UpdateDisplay();
        }
    }

    /// <summary>재조회 예약과 미수령 아이템이 있으면 거래를 잠근다.</summary>
    private bool CanTrade()
    {
        return IsCurrent && !IsBusy && !_refreshOnIdle && _catalog != null && _wallet != null &&
            (_wallet.pending == null || _wallet.pending.sequence == 0);
    }

    /// <summary>조회 대기 중에는 기존 상품의 거래를 잠그고 수령과 환불 상태를 표시한다.</summary>
    internal void UpdateDisplay()
    {
        if (!IsCurrent)
        {
            return;
        }
        bool isLoadingBalance = _busy && _catalog == null;
        string status = _deliveryNotice ?? _message;
        if (!IsBusy && _catalog != null && _deliveryNotice == null && _wallet?.balance < 0)
        {
            status = "환불로 잔액 부족 · 충전 후 교환 가능";
        }
        _view.ShowWallet(_wallet, status, !IsBusy, isLoadingBalance);
        if (_catalog == null)
        {
            return;
        }

        bool available = CanTrade();
        if (_view.ShowingPacks)
        {
            ShowDiamondPacks(available);
            return;
        }

        int index = 0;
        foreach (ItemOffer offer in _catalog.offers)
        {
            if (ItemCatalog.TryGetItem(offer.itemId, out ItemConfig item))
            {
                bool affordable = _wallet != null && _wallet.balance >= offer.cost;
                _view.ShowItem(index++, item.Icon, item.DisplayName, offer.count, offer.cost,
                    available && _deliveryNotice == null && _wallet?.balance >= 0, affordable, () => ShowExchangeDialog(item, offer));
            }
        }
    }

    /// <summary>충전 탭에서 조회한 상품 가격을 구매 확정 시점까지 유지한다.</summary>
    private void ShowDiamondPacks(bool available)
    {
        int index = 0;
        foreach (DiamondPack pack in _catalog.products)
        {
#if UNITY_EDITOR
            bool canBuy = available;
            string price = string.IsNullOrWhiteSpace(pack.previewPrice) ? "모의 결제" : pack.previewPrice;
#else
            bool canBuy = available && IapService.CanPurchase(pack.id);
            string price = IapService.TryGetPrice(pack.id, out string value) ? value : "준비 중";
#endif
            _view.ShowPack(index++, pack.amount, price, canBuy, () => RequestPurchase(pack, price));
        }
    }

    /// <summary>스토어 연결이나 조회 실패 시 주문 내역을 다시 확인한다.</summary>
    private void HandleStoreStateChanged(IapState state)
    {
        if (state == IapState.Disconnected || state == IapState.InitializationFailed ||
            state == IapState.ProductFetchFailed || state == IapState.PurchaseFetchFailed)
        {
            ScheduleRefresh("결제 연결 실패");
        }
        UpdateDisplay();
    }

    /// <summary>직접 요청한 충전에만 수령음을 재생하고 지급이나 확정이 끊긴 주문은 재조회한다.</summary>
    private void HandlePurchaseFinished(string productId, IapPurchaseStatus status)
    {
        if (_requestedPack != null && _requestedPack == productId)
        {
            _requestedPack = null;
            if (IsCurrent && status == IapPurchaseStatus.Confirmed)
            {
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
            }
        }

        _message = status switch
        {
            IapPurchaseStatus.Cancelled => "결제 취소",
            IapPurchaseStatus.Deferred => "결제 승인 대기 중",
            IapPurchaseStatus.DeliveryFailed => "지급 확인 필요",
            IapPurchaseStatus.ConfirmationFailed => "지급 완료 · 확정 대기",
            IapPurchaseStatus.Confirmed => "다이아 충전 완료",
            _ => "결제 실패"
        };
        if (status == IapPurchaseStatus.DeliveryFailed || status == IapPurchaseStatus.ConfirmationFailed ||
            status == IapPurchaseStatus.Failed)
        {
            ScheduleRefresh(_message);
        }
        UpdateDisplay();
    }

    /// <summary>다른 계정이나 전투 씬으로 넘어가는 동안 이전 로비의 응답을 적용하지 않는다.</summary>
    public void Dispose()
    {
        _disposed = true;
        IapService.StateChanged -= HandleStoreStateChanged;
        IapService.PurchaseFinished -= HandlePurchaseFinished;
        IapService.Shutdown();
        _client.Dispose();
        if (_view != null)
        {
            _view.SetShop(null);
        }
    }
}

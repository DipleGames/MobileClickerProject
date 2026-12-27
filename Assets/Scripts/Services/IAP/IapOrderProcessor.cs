using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;

/// <summary>구매 창 결과와 지급 및 스토어 확정 결과를 구분한다.</summary>
public enum IapPurchaseStatus
{
    Cancelled,
    Failed,
    Deferred,
    DeliveryFailed,
    ConfirmationFailed,
    Confirmed
}

/// <summary>한 실행에서 같은 거래의 지급을 직렬화하고 지급 성공 후에만 스토어에 확정을 요청한다.</summary>
internal sealed class IapOrderProcessor
{
    private readonly Action<PendingOrder> _confirm; // 지급이 끝난 주문만 스토어에 확정 요청한다.
    private readonly Func<PendingOrder, Task<bool>> _deliverAsync; // 검증과 중복 확인을 거쳐 지급을 영구 기록한다.
    private readonly Action<string, IapPurchaseStatus> _notify; // 민감한 거래 정보 없이 상품별 결과를 전달한다.
    private readonly Dictionary<string, string> _pending = new(); // 미확정 거래 ID별로 재구매를 막을 상품 ID다.
    private readonly HashSet<string> _delivered = new(); // 확정 재시도 시 다시 지급하지 않을 거래다.
    private readonly HashSet<string> _confirmed = new(); // 확정 후 늦게 도착한 중복 콜백을 걸러낸다.
    private readonly HashSet<string> _retryable = new(); // 다음 스토어 조회에서 다시 처리할 실패 거래다.
    private readonly Dictionary<string, int> _confirming = new(); // 거래별 최신 확정 요청 번호다.
    private int _attempt; // 재연결 전에 예약한 응답 대기와 새 요청을 구분한다.
    private bool _stopped; // 종료 뒤 도착한 지급 결과의 확정과 알림을 막는다.

    /// <summary>현재 세션의 스토어 확정 요청과 서버 지급 처리기를 연결한다.</summary>
    internal IapOrderProcessor(Action<PendingOrder> confirm, Func<PendingOrder, Task<bool>> deliverAsync,
        Action<string, IapPurchaseStatus> notify)
    {
        _confirm = confirm;
        _deliverAsync = deliverAsync;
        _notify = notify;
    }

    /// <summary>지급 중이거나 확정되지 않은 같은 상품이 있는지 확인한다.</summary>
    internal bool HasPendingOrder(string productId)
    {
        return _pending.ContainsValue(productId);
    }

    /// <summary>새 조회에서만 실패한 주문의 재전달을 허용하고 처리 중인 주문은 유지한다.</summary>
    internal void PrepareRetry()
    {
        foreach (string transactionId in _retryable)
        {
            _pending.Remove(transactionId);
        }
        _retryable.Clear();
    }

    /// <summary>확정 대기를 해제하고 재접속 시 실제로 미확정인 거래만 다시 확정한다.</summary>
    internal void HandleStoreDisconnected()
    {
        _confirming.Clear();
        _retryable.UnionWith(_delivered);
    }

    /// <summary>같은 거래는 지급 또는 확정 단계부터 이어가고 응답이 끊긴 확정 요청은 재조회한다.</summary>
    internal async Task ProcessOrderAsync(PendingOrder order, string productId)
    {
        string transactionId = order.Info.TransactionID;
        if (_stopped || _pending.ContainsKey(transactionId) || _confirmed.Contains(transactionId))
        {
            return;
        }

        bool delivered = _delivered.Contains(transactionId);
        _pending.Add(transactionId, productId);
        try
        {
            if (!delivered)
            {
                delivered = await _deliverAsync(order);
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"인앱결제 지급 처리 실패 ({exception.GetType().Name})");
        }

        if (_stopped)
        {
            return;
        }
        if (!delivered)
        {
            _retryable.Add(transactionId);
            _notify(productId, IapPurchaseStatus.DeliveryFailed);
            return;
        }

        _delivered.Add(transactionId);
        try
        {
            int attempt = ++_attempt;
            _confirming[transactionId] = attempt;
            _confirm(order);
            _ = WaitForConfirmationAsync(transactionId, productId, attempt);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"인앱결제 확정 요청 실패 ({exception.GetType().Name})");
            HandleConfirmationFailed(transactionId, productId);
        }
    }

    /// <summary>먼저 종료되거나 재시도된 요청에는 이전 타이머가 영향을 주지 않게 한다.</summary>
    private async Task WaitForConfirmationAsync(string transactionId, string productId, int attempt)
    {
        await Task.Delay(30000);
        if (!_stopped && _confirming.TryGetValue(transactionId, out int current) && current == attempt)
        {
            HandleConfirmationFailed(transactionId, productId);
        }
    }

    /// <summary>확정 응답이 오면 대기를 해제하고 실패와 정상 확정을 구분한다.</summary>
    internal void HandlePurchaseConfirmed(Order order)
    {
        string transactionId = order.Info?.TransactionID;
        if (string.IsNullOrEmpty(transactionId) || !_delivered.Contains(transactionId) ||
            !_pending.TryGetValue(transactionId, out string productId))
        {
            return;
        }

        _confirming.Remove(transactionId);
        if (order is ConfirmedOrder)
        {
            _pending.Remove(transactionId);
            _delivered.Remove(transactionId);
            _confirmed.Add(transactionId);
            _retryable.Remove(transactionId);
            _notify(productId, IapPurchaseStatus.Confirmed);
        }
        else
        {
            HandleConfirmationFailed(transactionId, productId);
        }
    }

    /// <summary>확정 대기를 해제하고 저장한 지급 결과를 유지해 다음 조회에서 확정만 재시도한다.</summary>
    private void HandleConfirmationFailed(string transactionId, string productId)
    {
        _confirming.Remove(transactionId);
        _retryable.Add(transactionId);
        _notify(productId, IapPurchaseStatus.ConfirmationFailed);
    }

    /// <summary>종료된 세션의 비동기 지급 완료가 다음 세션을 변경하지 않도록 한다.</summary>
    internal void Stop()
    {
        _stopped = true;
    }
}

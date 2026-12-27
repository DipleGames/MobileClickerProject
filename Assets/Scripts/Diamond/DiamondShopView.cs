using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>로비 다이아 영역에서 여는 상점이다. 탭을 전환할 때 같은 그리드와 카드를 재사용한다.</summary>
public sealed class DiamondShopView : Popup
{
    [SerializeField] private string _serverAddress; // 배포한 HTTPS 서버 주소를 지정하기 전에는 기기에서 상점을 열지 않는다.
    [SerializeField] private Button _openButton; // 로비의 다이아 영역에 맞춰 붙일 투명 버튼이다.
    [SerializeField] private Button _closeButton; // 창을 닫는 버튼이다.
    [SerializeField] private Button _backdrop; // 패널 바깥을 누르면 창을 닫는다.
    [SerializeField] private Button _refreshButton; // 연결과 미수령 아이템 저장을 다시 시도한다.
    [SerializeField] private RectTransform _panelBounds; // 팝업 열기 연출과 별도로 안전 영역에 맞춰 축소한다.
    [SerializeField] private TMP_Text _status; // 연결 상태와 최근 요청 결과를 표시한다.
    [SerializeField] private TMP_Text _walletBalance; // 상점에서 확인할 현재 잔액이다.
    [SerializeField] private Button _addButton; // 잔액 옆에서 충전 탭으로 이동한다.
    [SerializeField] private Button _itemsTab; // 다이아로 살 수 있는 아이템 목록이다.
    [SerializeField] private Button _packsTab; // 스토어 충전 상품 목록이다.
    [SerializeField] private Sprite _selectedTab; // 선택된 탭의 밝은 배경이다.
    [SerializeField] private Sprite _normalTab; // 선택할 수 있는 탭의 어두운 배경이다.
    [SerializeField] private RectTransform _tabPointer; // 현재 탭 아래의 삼각형 표시다.
    [SerializeField] private ScrollRect _list; // 상품 수가 많으면 세로로 스크롤한다.
    [SerializeField] private ShopProductCard _template; // 서버 상품 수만큼 생성할 상점 카드다.
    [SerializeField] private ShopPurchaseDialog _dialog; // 상품을 선택한 뒤 수량과 총액을 확인한다.
    [SerializeField] private Sprite _stack; // 소량 충전 그림이다.
    [SerializeField] private Sprite _pouch; // 중간 수량의 충전 그림이다.
    [SerializeField] private Sprite _chest; // 대량 충전 그림이다.
    private readonly List<ShopProductCard> _cards = new(); // 두 탭에서 공유하는 상품 카드다.
    private TMP_Text _balance; // 로비 상단 보유량 표시다.
    private DiamondShop _shop; // 현재 프로필에만 유효한 상점이다.

    internal string ServerAddress => ShopAccount.GetServerAddress(_serverAddress);
    internal bool ShowingPacks { get; private set; }
    internal int OpenVersion { get; private set; }

    /// <summary>로비의 다이아 영역을 누르면 상점이 열리도록 연결한다.</summary>
    internal void Bind(TMP_Text balance)
    {
        _balance = balance;
        _openButton.transform.SetParent(balance.transform.parent, false);
        _openButton.onClick.AddListener(Open);
        _closeButton.onClick.AddListener(Close);
        _backdrop.onClick.AddListener(Close);
        _refreshButton.onClick.AddListener(RequestRefresh);
        _itemsTab.onClick.AddListener(ShowItems);
        _packsTab.onClick.AddListener(ShowPacks);
        _addButton.onClick.AddListener(ShowPacks);
        SetShop(null);
    }

    /// <summary>계정 변경 중에는 잔액과 구매 경로를 비우고 이전 상점을 닫는다.</summary>
    internal void SetShop(DiamondShop shop)
    {
        _shop = shop;
        _openButton.gameObject.SetActive(shop != null);
        _balance.text = "-";
        HideCards();
        if (overlay.activeSelf)
        {
            Close();
        }
    }

    /// <summary>상점 창을 닫아도 같은 로비의 미완료 거래를 확인한다.</summary>
    private void Update()
    {
        _shop?.CheckRecovery();
    }

    /// <summary>외부 결제창에서 돌아올 때 결과가 누락된 주문을 확인한다.</summary>
    private void OnApplicationPause(bool paused)
    {
        if (!paused && _shop != null)
        {
            _shop.HandleResume();
        }
    }

    /// <summary>상점을 열 때마다 아이템 탭을 선택하고 최신 상품표를 요청한다.</summary>
    public override void Open()
    {
        if (_shop == null || overlay.activeSelf)
        {
            return;
        }
        base.Open();
        OpenVersion++;
        ResizePanel();
        _shop.RefreshOnOpen();
        ShowItems();
    }

    /// <summary>구매 확인을 닫고 준비 중인 결제창이 뒤늦게 열리지 않도록 한다.</summary>
    public override void Close()
    {
        OpenVersion++;
        _dialog.Hide();
        base.Close();
    }

    /// <summary>상품이 변경된 거래를 자동 재시도하지 않고 현재 상점 위에 안내한다.</summary>
    internal void ShowOfferChanged()
    {
        if (overlay.activeSelf)
        {
            _dialog.ShowOfferChanged();
        }
    }

    /// <summary>화면 비율이나 안전 영역이 바뀌면 카드 세 개가 모두 들어오게 맞춘다.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (_panelBounds != null && _panelBounds.gameObject.activeInHierarchy)
        {
            ResizePanel();
        }
    }

    /// <summary>작은 화면에서는 상점과 확인창을 같은 비율로 줄인다.</summary>
    private void ResizePanel()
    {
        Rect area = ((RectTransform)transform).rect;
        Vector2 size = _panelBounds.sizeDelta;
        float scale = Mathf.Min(area.width / (size.x + 48f), area.height / (size.y + 48f));
        _panelBounds.localScale = Vector3.one * Mathf.Clamp01(scale);
        _dialog.SetScale(_panelBounds.localScale);
    }

    /// <summary>다이아로 살 수 있는 아이템을 보여준다.</summary>
    private void ShowItems()
    {
        SelectTab(false);
    }

    /// <summary>결제를 시작하지 않고 충전 상품으로 이동한다.</summary>
    private void ShowPacks()
    {
        SelectTab(true);
    }

    /// <summary>추가 통신 없이 현재 상품 목록에서 선택한 탭만 다시 그린다.</summary>
    private void SelectTab(bool packs)
    {
        ShowingPacks = packs;
        _itemsTab.image.sprite = packs ? _normalTab : _selectedTab;
        _packsTab.image.sprite = packs ? _selectedTab : _normalTab;
        _tabPointer.SetParent(packs ? _packsTab.transform : _itemsTab.transform, false);
        _addButton.gameObject.SetActive(!packs);
        _list.StopMovement();
        _list.content.anchoredPosition = Vector2.zero;
        _shop?.UpdateDisplay();
    }

    /// <summary>현재 프로필로 상품과 지갑을 다시 요청한다.</summary>
    private void RequestRefresh()
    {
        _shop?.RequestRefresh();
    }

    /// <summary>상품 변경 안내는 유지하고 로비와 상점에 같은 조회 상태 또는 잔액을 표시한다.</summary>
    internal void ShowWallet(DiamondWallet wallet, string message, bool canRefresh, bool isLoadingBalance)
    {
        if (!_dialog.ShowingChange)
        {
            _dialog.Hide();
        }
        _balance.text = isLoadingBalance ? "조회중" : wallet?.balance.ToString("N0") ?? "-";
        _walletBalance.text = _balance.text;
        _status.text = message;
        _refreshButton.interactable = canRefresh;
        HideCards();
    }

    /// <summary>아이템 그림과 교환 비용을 같은 카드에 표시한다.</summary>
    internal void ShowItem(int index, Sprite icon, string title, int count, int cost,
        bool available, bool affordable, Action exchange)
    {
        GetCard(index).ShowItem(icon, title, count, cost, available, affordable, exchange);
    }

    /// <summary>구매 가능한 범위에서 아이템 묶음 수를 선택한다.</summary>
    internal void ShowExchangeDialog(ItemConfig item, ItemOffer offer, long balance, int limit, Action<int> exchange)
    {
        _dialog.ShowItem(item, offer, balance, limit, exchange);
    }

    /// <summary>충전 카드와 확인창이 같은 그림과 가격을 표시하도록 연결한다.</summary>
    internal void ShowPack(int index, int amount, string price, bool available, Action purchase)
    {
        Sprite icon = amount >= 1000 ? _chest : amount >= 500 ? _pouch : _stack;
        GetCard(index).ShowPack(icon, amount, price, available, () => _dialog.ShowPack(icon, amount, price, purchase));
    }

    /// <summary>이전에 표시한 수량을 넘어갈 때만 새 카드를 만든다.</summary>
    private ShopProductCard GetCard(int index)
    {
        if (index == _cards.Count)
        {
            _cards.Add(Instantiate(_template, _list.content));
        }
        return _cards[index];
    }

    /// <summary>프로필이나 상품 목록이 바뀔 때 남은 버튼과 연결을 비운다.</summary>
    private void HideCards()
    {
        foreach (ShopProductCard card in _cards)
        {
            card.Hide();
        }
    }
}

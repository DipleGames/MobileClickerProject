using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>확정 전까지 구매 수량과 예상 금액만 계산한다.</summary>
public sealed class ShopPurchaseDialog : MonoBehaviour
{
    [SerializeField] private RectTransform _window; // 상점과 같은 비율로 축소할 확인창이다.
    [SerializeField] private CanvasGroup _shopPanel; // 확인 중 뒤쪽 상품과 탭의 입력을 막는다.
    [SerializeField] private TMP_Text _question; // 구매 질문과 상품 변경 안내를 번갈아 표시한다.
    [SerializeField] private TMP_Text _cancelLabel; // 안내 중에는 확인 버튼으로 사용한다.
    [SerializeField] private GameObject _product; // 안내 중 숨기는 상품 영역이다.
    [SerializeField] private GameObject _totals; // 안내 중 숨기는 결제 금액 영역이다.
    [SerializeField] private Image _icon; // 선택한 상품의 그림이다.
    [SerializeField] private TMP_Text _title; // 상품 이름이다.
    [SerializeField] private TMP_Text _received; // 구매 후 받을 전체 수량이다.
    [SerializeField] private GameObject _selector; // 아이템 구매에만 사용하는 수량 조절 영역이다.
    [SerializeField] private Button _minus; // 한 묶음을 뺀다.
    [SerializeField] private Button _plus; // 한 묶음을 더한다.
    [SerializeField] private Button _max; // 살 수 있는 최대 수량을 선택한다.
    [SerializeField] private TMP_Text _quantityLabel; // 선택한 묶음 수다.
    [SerializeField] private TMP_Text _total; // 다이아 총액 또는 스토어 가격이다.
    [SerializeField] private TMP_Text _notice; // 예상 잔액 또는 결제 안내다.
    [SerializeField] private Button _cancel; // 요청을 보내지 않고 돌아간다.
    [SerializeField] private Button _confirm; // 선택한 조건으로 한 번만 요청한다.
    [SerializeField] private Sprite _itemButton; // 다이아를 사용하는 버튼이다.
    [SerializeField] private Sprite _packButton; // 스토어 결제 버튼이다.
    private ItemOffer _offer; // 수량을 조절할 아이템의 묶음당 지급량과 가격이다.
    private long _balance; // 확인창을 열 때의 다이아 잔액이다.
    private int _limit; // 현재 살 수 있는 최대 묶음 수다.
    private int _quantity; // 확정할 구매 수량이다.
    private Action<int> _onConfirm; // 창을 닫을 때 해제할 현재 상품의 요청이다.
    private Vector2 _cancelPosition; // 안내를 닫을 때 복원할 원래 버튼 위치다.
    private Vector2 _questionSize; // 안내를 닫을 때 복원할 질문 영역이다.

    internal bool ShowingChange { get; private set; }

    /// <summary>재사용하는 버튼에 수량 변경과 확인 동작을 한 번만 연결한다.</summary>
    private void Awake()
    {
        _minus.onClick.AddListener(() => SetQuantity(_quantity - 1));
        _plus.onClick.AddListener(() => SetQuantity(_quantity + 1));
        _max.onClick.AddListener(() => SetQuantity(_limit));
        _cancel.onClick.AddListener(Hide);
        _confirm.onClick.AddListener(ConfirmPurchase);
    }

    /// <summary>전체 화면을 덮는 입력 차단 영역은 유지하고 창만 축소한다.</summary>
    internal void SetScale(Vector3 scale)
    {
        _window.localScale = scale;
    }

    /// <summary>한 묶음부터 시작해 받는 개수와 총액을 표시한다.</summary>
    internal void ShowItem(ItemConfig item, ItemOffer offer, long balance, int limit, Action<int> exchange)
    {
        _offer = offer;
        _balance = balance;
        _limit = limit;
        _selector.SetActive(true);
        _confirm.image.sprite = _itemButton;
        SetQuantity(1);
        Show(item.Icon, item.DisplayName, exchange);
    }

    /// <summary>고정 수량의 다이아 상품과 실제 결제 단계에 사용할 가격을 표시한다.</summary>
    internal void ShowPack(Sprite icon, int amount, string price, Action purchase)
    {
        _selector.SetActive(false);
        _quantity = 1;
        _confirm.image.sprite = _packButton;
        _received.text = $"다이아 {amount:N0}개";
        _total.text = price;
#if UNITY_EDITOR
        _notice.text = "모의 결제 · 실제 청구 없음";
#else
        _notice.text = "Google Play 결제창으로 이동합니다";
#endif
        Show(icon, "다이아 충전", _ => purchase());
    }

    /// <summary>현재 주문만 활성화하고 상점 목록의 입력을 잠근다.</summary>
    private void Show(Sprite icon, string title, Action<int> confirm)
    {
        _icon.sprite = icon;
        _title.text = title;
        _onConfirm = confirm;
        _shopPanel.interactable = false;
        gameObject.SetActive(true);
    }

    /// <summary>묶음 수가 바뀔 때 최종 지급량과 차감 후 잔액을 함께 갱신한다.</summary>
    private void SetQuantity(int quantity)
    {
        _quantity = Mathf.Clamp(quantity, 1, _limit);
        _minus.interactable = _quantity > 1;
        _plus.interactable = _max.interactable = _quantity < _limit;
        _quantityLabel.text = _offer.count == 1 ? $"{_quantity:N0}개" : $"{_quantity:N0}묶음";
        _received.text = $"받는 수량  {_offer.count * _quantity:N0}개";
        long cost = (long)_offer.cost * _quantity;
        _total.text = $"다이아 {cost:N0}개";
        _notice.text = $"구매 후 잔액  {_balance - cost:N0} 다이아";
    }

    /// <summary>중복 입력이 같은 주문을 호출하지 않도록 먼저 창과 연결을 정리한다.</summary>
    private void ConfirmPurchase()
    {
        Action<int> confirm = _onConfirm;
        Hide();
        confirm?.Invoke(_quantity);
    }

    /// <summary>기존 주문을 버리고 결제 동작이 없는 확인 버튼 하나만 보여준다.</summary>
    internal void ShowOfferChanged()
    {
        Hide();
        ShowingChange = true;
        _shopPanel.interactable = false;
        _product.SetActive(false);
        _totals.SetActive(false);
        _selector.SetActive(false);
        _confirm.gameObject.SetActive(false);
        _cancelPosition = _cancel.image.rectTransform.anchoredPosition;
        _cancel.image.rectTransform.anchoredPosition = Vector2.zero;
        _cancelLabel.text = "확인";
        _questionSize = _question.rectTransform.sizeDelta;
        _question.rectTransform.sizeDelta = new Vector2(_questionSize.x, 150f);
        _question.text = "상품 정보가 변경되었습니다.\n다시 확인해 주세요.";
        gameObject.SetActive(true);
    }

    /// <summary>기존 구매 요청을 버리고 변경 안내에 사용한 영역을 구매용으로 복원한다.</summary>
    internal void Hide()
    {
        if (ShowingChange)
        {
            ShowingChange = false;
            _question.text = "정말 구매하시겠습니까?";
            _question.rectTransform.sizeDelta = _questionSize;
            _cancelLabel.text = "취소";
            _cancel.image.rectTransform.anchoredPosition = _cancelPosition;
            _product.SetActive(true);
            _totals.SetActive(true);
            _confirm.gameObject.SetActive(true);
        }
        _onConfirm = null;
        _offer = null;
        gameObject.SetActive(false);
        _shopPanel.interactable = true;
    }
}

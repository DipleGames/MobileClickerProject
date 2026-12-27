using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>아이템 교환과 다이아 충전의 가격 단위와 상품 그림을 구분한다.</summary>
public sealed class ShopProductCard : MonoBehaviour
{
    [SerializeField] private TMP_Text _title; // 상품 이름 또는 충전량이다.
    [SerializeField] private Image _icon; // 받침대 위에 표시하는 상품 그림이다.
    [SerializeField] private TMP_Text _quantity; // 교환으로 받을 아이템 개수다.
    [SerializeField] private Button _buyButton; // 표시된 가격으로 구매를 요청한다.
    [SerializeField] private TMP_Text _price; // 교환 비용 또는 스토어 가격이다.
    [SerializeField] private Image _currency; // 다이아를 소비하는 경우에만 표시한다.
    [SerializeField] private Sprite _exchangeButton; // 아이템 교환용 청록색 배경이다.
    [SerializeField] private Sprite _chargeButton; // 다이아 충전용 적갈색 배경이다.
    [SerializeField] private Color _itemTitle; // 아이템 이름 색상이다.
    [SerializeField] private Color _packTitle; // 충전량 색상이다.
    [SerializeField] private Color _lowBalance; // 잔액이 부족한 교환 가격을 강조한다.
    private Action _purchase; // 재사용 시 새 상품의 요청으로 교체한다.

    /// <summary>카드마다 한 번만 클릭을 구독한다.</summary>
    private void Awake()
    {
        _buyButton.onClick.AddListener(HandleBuyClicked);
    }

    /// <summary>아이템 수량과 지불할 다이아 개수를 함께 표시한다.</summary>
    internal void ShowItem(Sprite icon, string title, int count, int cost, bool available, bool affordable, Action exchange)
    {
        _title.color = _itemTitle;
        _quantity.text = $"{count:N0}개";
        _quantity.gameObject.SetActive(true);
        _currency.gameObject.SetActive(true);
        _price.color = affordable ? _itemTitle : _lowBalance;
        _buyButton.image.sprite = _exchangeButton;
        Show(icon, title, cost.ToString("N0"), available, exchange);
    }

    /// <summary>충전량은 제목에 표시하고 버튼 전체 폭을 현지 통화 가격에 사용한다.</summary>
    internal void ShowPack(Sprite icon, int amount, string price, bool available, Action purchase)
    {
        _title.color = _packTitle;
        _quantity.gameObject.SetActive(false);
        _currency.gameObject.SetActive(false);
        _price.color = _itemTitle;
        _buyButton.image.sprite = _chargeButton;
        Show(icon, $"다이아 {amount:N0}개", price, available, purchase);
    }

    /// <summary>화면에 표시할 상품과 클릭할 때 사용할 요청을 함께 바꾼다.</summary>
    private void Show(Sprite icon, string title, string price, bool available, Action purchase)
    {
        _icon.sprite = icon;
        _title.text = title;
        _price.text = price;
        _buyButton.interactable = available;
        _purchase = purchase;
        gameObject.SetActive(true);
    }

    /// <summary>이전 탭이나 계정의 구매 요청을 해제한다.</summary>
    internal void Hide()
    {
        _purchase = null;
        gameObject.SetActive(false);
    }

    /// <summary>현재 카드에 연결된 주문만 전달한다.</summary>
    private void HandleBuyClicked()
    {
        _purchase?.Invoke();
    }
}

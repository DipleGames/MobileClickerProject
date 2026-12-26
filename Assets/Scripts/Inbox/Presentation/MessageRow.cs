using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>글 제목과 상세 보기 입력을 담당하고 우편 행에서는 보상과 수령 버튼도 표시한다.</summary>
public sealed class MessageRow : MonoBehaviour
{
    [SerializeField] private Button _openButton; // 글을 눌러 상세 보기를 연다.
    [SerializeField] private TextMeshProUGUI _title; // 공지 또는 우편 제목이다.
    [SerializeField] private TextMeshProUGUI _number; // 공지 목록의 순번이다.
    [SerializeField] private Image _icon; // 우편에 첨부한 보상 그림이다.
    [SerializeField] private TextMeshProUGUI _reward; // 우편의 아이템 이름과 수량이다.
    [SerializeField] private Button _claimButton; // 목록에서 개별 우편을 받는 버튼이다.
    [SerializeField] private TextMeshProUGUI _claimLabel; // 현재 수령 상태다.

    private InboxMessage _message; // 현재 행에 연결된 글이다.
    private Action<InboxMessage> _showDetail; // 부모 팝업에 상세 보기를 요청한다.
    private Action<InboxMessage> _claim; // 부모 팝업에 개별 수령을 요청한다.

    /// <summary>표시 중인 행의 입력만 구독한다.</summary>
    private void OnEnable()
    {
        _openButton.onClick.AddListener(HandleOpenClicked);
        if (_claimButton != null)
        {
            _claimButton.onClick.AddListener(HandleClaimClicked);
        }
    }

    /// <summary>행을 재사용하기 전에 입력 구독을 정리한다.</summary>
    private void OnDisable()
    {
        _openButton.onClick.RemoveListener(HandleOpenClicked);
        if (_claimButton != null)
        {
            _claimButton.onClick.RemoveListener(HandleClaimClicked);
        }
    }

    /// <summary>글의 제목과 현재 조회 상태에 맞춰 상세 보기 버튼을 설정한다.</summary>
    internal void Bind(InboxMessage message, Action<InboxMessage> showDetail, bool interactable)
    {
        _message = message;
        _showDetail = showDetail;
        _title.text = message.Title;
        _openButton.interactable = interactable;
    }

    /// <summary>공지 목록의 순번을 표시한다.</summary>
    internal void SetNumber(int number)
    {
        _number.text = number.ToString("00");
    }

    /// <summary>우편 행에 첨부 보상과 수령 가능 여부를 표시한다.</summary>
    internal void SetReward(Sprite icon, string label, Action<InboxMessage> claim)
    {
        _icon.sprite = icon;
        _reward.text = _message.Reward.GetLabel();
        _claimLabel.text = label;
        _claim = claim;
        _claimButton.interactable = _openButton.interactable && claim != null;
    }

    /// <summary>현재 글을 상세 화면에 전달한다.</summary>
    private void HandleOpenClicked()
    {
        _showDetail?.Invoke(_message);
    }

    /// <summary>현재 우편만 수령하도록 요청한다.</summary>
    private void HandleClaimClicked()
    {
        _claim?.Invoke(_message);
    }
}

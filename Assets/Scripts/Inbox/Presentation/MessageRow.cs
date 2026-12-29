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
    [SerializeField] private TextMeshProUGUI _preview; // 공지 행에만 있는 본문 첫 줄이다.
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

    /// <summary>제목을 표시하고 조회 중에는 행 전체의 상세 보기 입력을 잠근다.</summary>
    internal void Bind(InboxMessage message, Action<InboxMessage> showDetail, bool interactable)
    {
        _message = message;
        _showDetail = showDetail;
        _title.text = message.Title;
        _openButton.interactable = interactable;
    }

    /// <summary>공지 순번과 본문 첫 줄을 표시한다. 긴 문장은 프리팹에서 한 줄로 줄인다.</summary>
    internal void SetNotice(int number)
    {
        _number.text = number.ToString("00");
        string body = _message.Body;
        int end = body.IndexOf('\n');
        _preview.text = end < 0 ? body : body.Substring(0, end).TrimEnd();
    }

    /// <summary>수령한 우편은 받기 버튼을 수령완료로 표시하고 비활성화하며, 행을 재사용할 때 보상과 색을 갱신한다.</summary>
    internal void SetReward(Sprite icon, bool claimed, Action<InboxMessage> claim)
    {
        _icon.sprite = icon;
        _reward.text = _message.Reward.GetLabel();
        _icon.color = claimed ? new Color32(165, 160, 178, 255) : Color.white;
        _title.color = claimed ? new Color32(188, 177, 197, 255) : new Color32(255, 242, 215, 255);
        _reward.color = claimed ? new Color32(169, 161, 180, 255) : new Color32(255, 219, 136, 255);
        _claimLabel.text = claimed ? "수령완료" : claim != null ? "받기" : "수령 불가";
        _claimLabel.color = claim != null ? new Color32(255, 241, 218, 255) : new Color32(198, 186, 207, 255);
        _claimButton.image.enabled = claimed || claim != null;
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

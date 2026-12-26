using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>우편의 보상과 수령 상태를 표시하고 화면에서 확인한 우편만 수령 요청한다.</summary>
public sealed class InboxPopup : MessagePopup
{
    [SerializeField] private GameObject _badge; // 로비의 미수령 우편 표시다.
    [SerializeField] private Image _rewardIcon; // 상세 화면에 표시하는 첨부 보상 그림이다.
    [SerializeField] private TextMeshProUGUI _rewardLabel; // 상세 화면의 보상 이름과 수량이다.
    [SerializeField] private Sprite _goldIcon; // 골드 보상 그림이다.

    private SaveData _profile; // 현재 우편의 수령 여부를 표시할 프로필이다.

    internal event Action<MailClaim> ClaimRequested; // 표시한 진행 번호와 선택한 우편을 로비에 전달한다.
    protected override string EmptyText => "도착한 우편이 없습니다.";

    /// <summary>선택된 프로필이 바뀌면 수령 상태와 우편함 접근 가능 여부를 함께 갱신한다.</summary>
    internal void SetProfile(SaveData data)
    {
        _profile = data;
        SetAvailable(data != null);
    }

    /// <summary>현재 화면에 연결된 프로필을 기준으로 수령 가능 여부를 조회한다.</summary>
    private bool CanClaim(InboxMessage message)
    {
        return MailClaim.CanClaim(_profile, message);
    }

    /// <summary>수령 가능한 우편이 있을 때만 로비 아이콘에 알림을 표시한다.</summary>
    protected override void UpdateDisplay()
    {
        _badge.SetActive(_profile != null && Messages != null && Array.Exists(Messages, CanClaim));
        base.UpdateDisplay();
    }

    /// <summary>아이템은 설정의 아이콘을, 골드는 공통 골드 아이콘을 사용한다.</summary>
    private Sprite GetIcon(PlayerReward reward)
    {
        return reward.Type == PlayerRewardType.Gold ? _goldIcon : reward.Item.Icon;
    }

    /// <summary>한 줄에 보상 그림과 이름, 수량, 개별 수령 버튼을 표시한다.</summary>
    protected override void UpdateRow(MessageRow row, InboxMessage message, int number)
    {
        bool available = CanClaim(message);
        string label = _profile.claimedMailIds.Contains(message.Id) ? "완료" : available ? "받기" : "불가";
        row.SetReward(GetIcon(message.Reward), label, available ? RequestSingle : null);
    }

    /// <summary>한 번에 받을 우편이 두 건 이상일 때만 모두 받기를 노출한다.</summary>
    protected override void UpdateListAction()
    {
        int count = 0;
        foreach (InboxMessage mail in Messages)
        {
            if (!CanClaim(mail))
            {
                continue;
            }
            count++;
            if (count == 2)
            {
                SetAction("모두 받기", RequestAll);
                return;
            }
        }
    }

    /// <summary>상세 본문 아래에도 같은 우편의 보상과 수령 상태를 표시한다.</summary>
    protected override void UpdateDetail()
    {
        _rewardIcon.sprite = GetIcon(Selected.Reward);
        _rewardLabel.text = Selected.Reward.GetLabel();
        bool available = CanClaim(Selected);
        string label = _profile.claimedMailIds.Contains(Selected.Id) ? "수령 완료" : available ? "보상 받기" : "수령 불가";
        SetAction(label, available ? () => RequestSingle(Selected) : null);
    }

    /// <summary>현재 창에서 선택한 우편 한 건의 재확인을 요청한다.</summary>
    private void RequestSingle(InboxMessage message)
    {
        if (IsOpen && !IsLoading && CanClaim(message))
        {
            ClaimRequested?.Invoke(new MailClaim(_profile, new[] { message }));
        }
    }

    /// <summary>현재 보이는 미수령 우편만 묶어서 요청한다. 조회 중 새로 도착한 우편은 제외한다.</summary>
    private void RequestAll()
    {
        InboxMessage[] available = Array.FindAll(Messages, CanClaim);
        if (available.Length > 0)
        {
            ClaimRequested?.Invoke(new MailClaim(_profile, available));
        }
    }
}

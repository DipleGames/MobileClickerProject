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
    [SerializeField] private TextMeshProUGUI _rewardStatus; // 상세 보상 옆에 수령 가능 여부와 완료 상태를 표시한다.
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

    /// <summary>우편 행에 보상과 수령 이력을 전달하고 받을 수 있는 우편에만 입력을 연결한다.</summary>
    protected override void UpdateRow(MessageRow row, InboxMessage message, int number)
    {
        bool available = CanClaim(message);
        bool claimed = _profile.claimedMailIds.Contains(message.Id);
        row.SetReward(GetIcon(message.Reward), claimed, available ? RequestSingle : null);
    }

    /// <summary>현재 받을 수 있는 우편이 두 건 이상이면 모두 받기에 건수를 표시한다.</summary>
    protected override void UpdateListAction()
    {
        int count = 0;
        foreach (InboxMessage mail in Messages)
        {
            if (CanClaim(mail))
            {
                count++;
            }
        }
        if (count >= 2)
        {
            SetAction($"모두 받기 ({count})", RequestAll);
        }
    }

    /// <summary>받을 수 있는 우편은 하단에 수령 버튼을 두고 나머지는 첨부 보상 옆에 상태를 표시한다.</summary>
    protected override void UpdateDetail()
    {
        _rewardIcon.sprite = GetIcon(Selected.Reward);
        _rewardLabel.text = Selected.Reward.GetLabel();
        if (CanClaim(Selected))
        {
            _rewardStatus.text = string.Empty;
            SetAction("보상 받기", () => RequestSingle(Selected));
            return;
        }

        bool claimed = _profile.claimedMailIds.Contains(Selected.Id);
        _rewardStatus.text = claimed ? "✓ 수령 완료" : "수령 불가";
        _rewardStatus.color = claimed ? new Color32(105, 235, 206, 255) : new Color32(198, 186, 207, 255);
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

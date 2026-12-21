using System;
using System.Collections.Generic;

/// <summary>수령 버튼을 눌렀을 때 선택된 우편과 진행 번호를 보존해 재조회와 저장 단계에서 같은 요청을 확인한다.</summary>
internal sealed class MailClaim
{
    private readonly InboxMessage[] _requested; // 개별 수령과 모두 받기에 공통으로 쓰는 선택 목록이다.
    private readonly long _revision; // 보상 확인 중 다른 진행으로 교체되면 지급하지 않는다.

    /// <summary>화면에 표시한 저장본과 수령 대상만 요청에 담는다.</summary>
    internal MailClaim(SaveData profile, InboxMessage[] requested)
    {
        _revision = profile.saveRevision;
        _requested = requested;
    }

    /// <summary>공지와 이미 수령한 우편은 지급 대상에서 제외한다.</summary>
    private static bool IsUnclaimed(SaveData data, InboxMessage mail)
    {
        return data != null && mail.Id > 0 && !data.claimedMailIds.Contains(mail.Id);
    }

    /// <summary>현재 프로필의 미수령 우편이고 지급할 수 있는 보상인지 확인한다.</summary>
    internal static bool CanClaim(SaveData data, InboxMessage mail)
    {
        return IsUnclaimed(data, mail) && RewardGiver.CanGrant(data, mail.Reward);
    }

    /// <summary>선택한 모든 우편이 최신 목록에도 같은 내용으로 남아 있는지 확인한다.</summary>
    internal bool IsPublished(InboxMessage[] published)
    {
        return published != null && _requested.Length > 0 &&
            Array.TrueForAll(_requested, mail => mail.Id > 0 && Array.Exists(published, mail.HasSameContent));
    }

    /// <summary>모든 첨부 보상을 임시 인벤토리에 지급해 보고 전부 성공할 때만 저장할 값에 반영한다.</summary>
    internal bool TryApplyRewards(SaveData data)
    {
        if (_requested.Length == 0 || data.saveRevision != _revision)
        {
            return false;
        }

        var pending = new SaveData
        {
            currentScore = data.currentScore,
            currentScoreExponent = data.currentScoreExponent,
            itemDatas = new List<ItemSaveData>(data.itemDatas),
            claimedMailIds = new List<int>(data.claimedMailIds)
        };
        foreach (InboxMessage mail in _requested)
        {
            if (!IsUnclaimed(pending, mail) || !RewardGiver.TryGrant(pending, mail.Reward))
            {
                return false;
            }
            pending.claimedMailIds.Add(mail.Id);
        }

        data.currentScore = pending.currentScore;
        data.currentScoreExponent = pending.currentScoreExponent;
        data.itemDatas = pending.itemDatas;
        data.claimedMailIds = pending.claimedMailIds;
        return true;
    }
}

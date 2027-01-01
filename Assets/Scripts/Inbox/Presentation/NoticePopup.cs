using System;

/// <summary>공지 목록과 본문을 표시하고 사용자가 선택한 숨김과 복원을 요청한다.</summary>
public sealed class NoticePopup : MessagePopup
{
    private readonly HiddenNotices _hidden = new(); // 기기에 저장된 오늘의 공지 숨김 상태다.

    protected override string EmptyText => Messages != null && Messages.Length > 0
        ? "모든 공지를 숨겼어요.\n자정이 지나면 다시 표시됩니다." : "등록된 공지가 없습니다.";

    /// <summary>목록이 바뀌거나 팝업을 다시 열면 새 한국 날짜에 맞춰 숨김 상태를 갱신한다.</summary>
    protected override void UpdateDisplay()
    {
        if (IsOpen)
        {
            _hidden.RefreshDate();
        }
        base.UpdateDisplay();
    }

    /// <summary>오늘 숨긴 공지와 같은 내용이면 목록에서 제외한다.</summary>
    protected override bool IsVisible(InboxMessage message)
    {
        return !_hidden.Contains(message);
    }

    /// <summary>숨긴 글을 제외한 공지 순번과 미리보기를 갱신한다.</summary>
    protected override void UpdateRow(MessageRow row, InboxMessage message, int number)
    {
        row.SetNotice(number);
    }

    /// <summary>현재 목록에서 숨긴 공지가 있을 때 직접 다시 표시할 수 있게 한다.</summary>
    protected override void UpdateListAction()
    {
        if (Array.Exists(Messages, _hidden.Contains))
        {
            SetAction("숨긴 공지 복원", RestoreNotices);
        }
    }

    /// <summary>공지 상세에서 목록으로 버튼 옆에 오늘 하루 숨기기 버튼을 표시한다.</summary>
    protected override void UpdateDetail()
    {
        SetAction("오늘 하루 숨기기", HideNotice);
    }

    /// <summary>선택한 글을 다음 한국 자정까지 이 기기에서 숨기고 목록으로 돌아간다.</summary>
    private void HideNotice()
    {
        _hidden.Hide(Selected);
        ShowList();
    }

    /// <summary>오늘 숨긴 글을 다시 표시한다.</summary>
    private void RestoreNotices()
    {
        _hidden.Clear();
        ShowList();
    }
}

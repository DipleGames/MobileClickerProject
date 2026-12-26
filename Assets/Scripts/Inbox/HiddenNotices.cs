using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>기기에서 오늘 숨긴 공지를 한국 날짜별로 복원하고 변경 사항을 저장한다.</summary>
internal sealed class HiddenNotices
{
    private const string HiddenKey = "Lobby.Notices.Hidden"; // 게임 진행과 분리해 기기에서만 쓰는 하루짜리 표시 설정이다.
    private readonly HashSet<string> _hidden = new(); // 한국 시간으로 오늘 숨긴 공지의 내용 식별자다.
    private string _day; // 다음 자정에 기존 숨김을 해제하기 위한 한국 날짜다.

    /// <summary>공통 시계의 한국 날짜가 바뀌면 이 기기의 숨김 목록을 다시 읽는다.</summary>
    internal void RefreshDate()
    {
        string today = GameTimeService.UtcNow.AddHours(9).ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        if (_day != today)
        {
            LoadHiddenNotices(today, PlayerPrefs.GetString(HiddenKey));
        }
    }

    /// <summary>저장한 날짜가 오늘과 같은 경우에만 지난 선택을 복원한다.</summary>
    private void LoadHiddenNotices(string today, string saved)
    {
        _day = today;
        _hidden.Clear();
        string[] parts = saved.Split('|');
        if (parts[0] == today)
        {
            for (int i = 1; i < parts.Length; i++)
            {
                _hidden.Add(parts[i]);
            }
        }
    }

    /// <summary>제목이나 본문이 바뀌면 새 공지로 취급한다.</summary>
    private static string GetNoticeKey(InboxMessage message)
    {
        return Hash128.Compute(message.Title + "\n" + message.Body).ToString();
    }

    /// <summary>현재 게시된 내용과 같은 공지를 오늘 숨겼는지 확인한다.</summary>
    internal bool Contains(InboxMessage message)
    {
        return _hidden.Count > 0 && _hidden.Contains(GetNoticeKey(message));
    }

    /// <summary>선택한 글을 다음 한국 자정까지 이 기기에서 숨긴다.</summary>
    internal void Hide(InboxMessage message)
    {
        RefreshDate();
        _hidden.Add(GetNoticeKey(message));
        PlayerPrefs.SetString(HiddenKey, _day + "|" + string.Join("|", _hidden));
        PlayerPrefs.Save();
    }

    /// <summary>오늘 숨긴 글 전체를 다시 표시할 수 있게 한다.</summary>
    internal void Clear()
    {
        _hidden.Clear();
        PlayerPrefs.DeleteKey(HiddenKey);
        PlayerPrefs.Save();
    }
}

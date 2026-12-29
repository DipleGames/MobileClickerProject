using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>우편함과 공지사항의 공통 목록, 상세 본문, 빈 화면 및 다시 읽기 입력을 관리한다.</summary>
public abstract class MessagePopup : Popup
{
    [SerializeField] private Button _openButton; // 로비에서 이 창을 여는 버튼이다.
    [SerializeField] private Button _backdrop; // 팝업 밖을 누르면 창을 닫는다.
    [SerializeField] private Button _closeButton; // 목록에서는 창을 닫고 상세에서는 목록으로 돌아간다.
    [SerializeField] private TextMeshProUGUI _closeLabel; // 닫기와 목록을 구분한다.
    [SerializeField] private Button _actionButton; // 목록 또는 상세의 추가 동작을 실행한다.
    [SerializeField] private TextMeshProUGUI _actionLabel; // 현재 추가 동작의 이름이다.
    [SerializeField] private RectTransform _panel; // 목록 행 수와 본문 높이에 맞춰 조절할 배경이다.
    [SerializeField] private ScrollRect _list; // 여러 글을 세로로 넘기는 목록이다.
    [SerializeField] private VerticalLayoutGroup _layout; // 목록의 행 간격과 정렬을 정한다.
    [SerializeField] private MessageRow _template; // 에디터에서 모양과 높이를 정하는 비활성 행이다.
    [SerializeField, Min(1)] private int _visibleRows = 4; // 스크롤 없이 보여줄 최대 행 수다.
    [SerializeField] private TextMeshProUGUI _status; // 로딩, 빈 목록과 오류 안내다.
    [SerializeField] private GameObject _detail; // 제목과 긴 본문을 담은 상세 영역이다.
    [SerializeField] private TextMeshProUGUI _title; // 선택한 글의 제목이다.
    [SerializeField] private ScrollRect _scroll; // 본문이 긴 경우 상하로 이동한다.
    [SerializeField] private TextMeshProUGUI _body; // 원격으로 받은 일반 텍스트 본문이다.

    private readonly List<MessageRow> _rows = new(); // 팝업을 다시 열 때 기존 행을 재사용한다.
    private bool _available; // 로비에서 계정과 저장본 선택을 마쳐 창을 열 수 있는지 나타낸다.
    private bool _offline; // 조회 실패와 비어 있는 목록을 구분한다.
    private Action _action; // 현재 하단 버튼에 연결한 동작이다.

    public event Action RefreshRequested; // 열기와 재시도 시 로비에서 새 목록을 조회한다.
    public bool IsOpen => overlay.activeSelf;
    protected bool IsLoading { get; private set; }
    protected InboxMessage[] Messages { get; private set; }
    protected InboxMessage Selected { get; private set; }
    protected abstract string EmptyText { get; }

    /// <summary>로비와 팝업의 버튼을 연결하고 현재 프로필의 상태를 표시한다.</summary>
    protected virtual void OnEnable()
    {
        _openButton.onClick.AddListener(Open);
        _backdrop.onClick.AddListener(Close);
        _closeButton.onClick.AddListener(HandleCloseClicked);
        _actionButton.onClick.AddListener(HandleActionClicked);
        UpdateDisplay();
    }

    /// <summary>로비를 벗어나면 입력 구독을 해제한다.</summary>
    protected virtual void OnDisable()
    {
        _openButton.onClick.RemoveListener(Open);
        _backdrop.onClick.RemoveListener(Close);
        _closeButton.onClick.RemoveListener(HandleCloseClicked);
        _actionButton.onClick.RemoveListener(HandleActionClicked);
    }

    /// <summary>로비에서 전달한 사용 가능 여부에 따라 창과 입력을 잠근다.</summary>
    internal void SetAvailable(bool available)
    {
        _available = available;
        if (!available && IsOpen)
        {
            Close();
        }
        UpdateDisplay();
    }

    /// <summary>팝업을 열 때 이전 선택을 지우고 새 목록의 첫 줄부터 표시한다.</summary>
    public override void Open()
    {
        if (!_available || IsOpen)
        {
            return;
        }
        Selected = null;
        ResetScroll(_list);
        base.Open();
        RequestRefresh();
    }

    /// <summary>중복 입력을 막고 현재 표시하는 글의 수령 상태를 재확인한다.</summary>
    internal void BeginLoading()
    {
        IsLoading = true;
        UpdateDisplay();
    }

    /// <summary>같은 글이 여전히 게시 중일 때만 열려 있던 상세 화면을 유지한다.</summary>
    internal void SetMessages(InboxMessage[] messages, bool offline)
    {
        IsLoading = false;
        _offline = offline;
        Messages = messages;
        if (Selected != null)
        {
            Selected = messages == null ? null : Array.Find(messages, m => Selected.HasSameContent(m));
        }
        UpdateDisplay();
    }

    /// <summary>로비에 최신 설정을 요청한다.</summary>
    private void RequestRefresh()
    {
        RefreshRequested?.Invoke();
    }

    /// <summary>목록이면 창을 닫고 상세이면 보던 목록으로 돌아간다.</summary>
    private void HandleCloseClicked()
    {
        if (Selected == null)
        {
            Close();
        }
        else if (!IsLoading)
        {
            ShowList();
        }
    }

    /// <summary>입력 가능한 상태일 때 하단 버튼의 현재 동작만 실행한다.</summary>
    private void HandleActionClicked()
    {
        if (IsOpen && !IsLoading)
        {
            _action?.Invoke();
        }
    }

    /// <summary>추가 동작이 있으면 하단 버튼에 문구와 입력을 연결하고, 없으면 닫기 버튼을 강조한다.</summary>
    protected void SetAction(string label, Action action)
    {
        _action = action;
        _closeButton.image.overrideSprite = action == null ? _actionButton.image.sprite : null;
        _actionLabel.text = label ?? string.Empty;
        _actionButton.interactable = !IsLoading && action != null;
        _actionButton.gameObject.SetActive(action != null);
    }

    /// <summary>선택을 지우고 목록으로 돌아간다.</summary>
    protected void ShowList()
    {
        Selected = null;
        UpdateDisplay();
    }

    /// <summary>선택한 글의 본문을 처음부터 표시한다.</summary>
    private void ShowDetail(InboxMessage message)
    {
        if (!IsOpen || IsLoading)
        {
            return;
        }
        Selected = message;
        ResetScroll(_scroll);
        UpdateDisplay();
    }

    /// <summary>이전 글의 이동 속도와 스크롤 위치를 초기화한다.</summary>
    private static void ResetScroll(ScrollRect scroll)
    {
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }

    /// <summary>목록과 상세를 전환하고 조회 실패와 빈 목록에 맞춰 안내와 하단 동작을 갱신한다.</summary>
    protected virtual void UpdateDisplay()
    {
        _openButton.interactable = _available;
        if (!IsOpen || !_available)
        {
            return;
        }

        bool detail = Selected != null;
        _detail.SetActive(detail);
        _closeLabel.text = detail ? "목록으로" : "닫기";
        _closeButton.interactable = !detail || !IsLoading;
        _status.gameObject.SetActive(false);
        SetAction(null, null);
        if (detail)
        {
            _list.gameObject.SetActive(false);
            _title.text = Selected.Title;
            _body.text = Selected.Body;
            float height = _body.GetPreferredValues(_body.text, _scroll.viewport.rect.width, Mathf.Infinity).y;
            SetPanelHeight(-_scroll.GetComponent<RectTransform>().sizeDelta.y + Mathf.Clamp(height + 20f, 170f, 480f));
            UpdateDetail();
            return;
        }

        int count = 0;
        if (Messages != null)
        {
            foreach (InboxMessage message in Messages)
            {
                if (!IsVisible(message))
                {
                    continue;
                }
                if (count == _rows.Count)
                {
                    _rows.Add(Instantiate(_template, _list.content));
                }
                MessageRow row = _rows[count++];
                row.gameObject.SetActive(true);
                row.Bind(message, ShowDetail, !IsLoading);
                UpdateRow(row, message, count);
            }
        }
        for (int i = count; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }

        int visible = Mathf.Clamp(count, 1, _visibleRows);
        float rowsHeight = visible * _template.GetComponent<RectTransform>().rect.height + (visible - 1) * _layout.spacing;
        SetPanelHeight(-_list.GetComponent<RectTransform>().sizeDelta.y + rowsHeight + _layout.padding.vertical);
        _list.gameObject.SetActive(count > 0);
        _status.gameObject.SetActive(count == 0);
        if (count == 0)
        {
            _status.text = IsLoading ? "불러오는 중…" : _offline ? "목록을 불러오지 못했어요.\n인터넷 연결을 확인하고 다시 시도해 주세요."
                : Messages == null ? "목록을 불러오지 못했습니다." : EmptyText;
            SetAction(_offline || Messages == null ? "다시 시도" : "새로고침", RequestRefresh);
        }
        if (Messages != null)
        {
            UpdateListAction();
        }
    }

    /// <summary>에디터에 지정한 여백은 유지하면서 안전 영역 안에서만 창 높이를 늘린다.</summary>
    private void SetPanelHeight(float height)
    {
        float available = ((RectTransform)_panel.parent).rect.height;
        _panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, available > 0 ? Mathf.Min(height, available) : height);
    }

    /// <summary>현재 목록에 표시할 글을 판정한다.</summary>
    protected virtual bool IsVisible(InboxMessage message)
    {
        return true;
    }

    /// <summary>목록의 한 줄에 종류별 표시와 입력을 연결한다.</summary>
    protected abstract void UpdateRow(MessageRow row, InboxMessage message, int number);

    /// <summary>목록 하단의 추가 동작을 설정한다.</summary>
    protected abstract void UpdateListAction();

    /// <summary>상세 내용에 맞는 추가 정보와 버튼을 설정한다.</summary>
    protected abstract void UpdateDetail();
}

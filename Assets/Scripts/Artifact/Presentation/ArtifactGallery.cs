using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>같은 슬롯과 선택을 한 줄 페이지와 세로 도감에서 공유한다.</summary>
public sealed class ArtifactGallery : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private enum Filter
    {
        All,
        Owned,
        Locked
    }

    private const int Columns = 5; // 접힌 한 페이지와 펼친 한 행의 칸 수다.
    private const float MaxLift = 1.32f; // 기본 도감 높이에 대한 최대 확장 비율이다.
    [SerializeField] private Button _openEffects; // 도감 오른쪽에서 보유 효과를 연다.
    [SerializeField] private ArtifactEffectPanel _effectPanel; // 전체 보유 유물의 효과 합계다.
    [SerializeField] private GameObject _header; // 효과별 목록을 보고 있지 않을 때의 기본 제목이다.
    [SerializeField] private Button _clearEffect; // 효과 필터를 지우고 보유 상태 필터만 유지한다.
    [SerializeField] private TMP_Text _effectLabel; // 선택한 능력치와 해제 표시다.
    private ArtifactEffectType? _effectFilter; // 전체, 획득, 미획득에 함께 적용할 능력치다.
    private int _matchingCount; // 보유 상태 탭을 바꿔도 펼친 높이를 유지할 효과별 유물 수다.
    [SerializeField] private RectTransform _panel; // 하단 메뉴 안에서 위로 열리는 도감이다.
    [SerializeField] private ScrollRect _scroll; // 펼쳤을 때만 세로 입력을 받는다.
    [SerializeField] private ArtifactSlot _slotPrefab; // 도감 전체에서 공유하는 슬롯 원본이다.
    [SerializeField] private ArtifactInfoPanel _info; // 스크롤과 독립된 상세 영역이다.
    [SerializeField] private RectTransform _progressRow; // 펼친 도감의 필터와 슬롯 사이에 고정할 수집 현황 영역이다.
    [SerializeField] private ArtifactCollectionGauge _collectionGauge; // 전체 카탈로그의 수집률을 그린다.
    [SerializeField] private TMP_Text _collectionCount; // 수집 현황 오른쪽의 보유 수와 전체 개수다.
    [SerializeField] private TMP_Text _pageLabel; // 접힌 도감의 현재 페이지와 전체 페이지다.
    [SerializeField] private Button _previous; // 이전 다섯 칸으로 이동한다.
    [SerializeField] private Button _next; // 다음 다섯 칸으로 이동한다.
    [SerializeField] private Button _toggle; // 목록을 펼치고 접는다.
    [SerializeField] private TMP_Text _toggleLabel; // 현재 가능한 전환 동작이다.
    [SerializeField] private RectTransform _shelf; // 펼쳤을 때 추가로 가리는 하단 영역이다.
    [SerializeField] private Button[] _filters; // 전체, 획득, 미획득 순서의 선택 버튼이다.
    [SerializeField] private ArtifactSortMenu _sortMenu; // 펼친 목록의 정렬 기준을 선택한다.
    private ArtifactSortOrder _sortOrder; // 미획득 탭으로 옮겨도 마지막으로 고른 정렬을 기억한다.
    [SerializeField] private TMP_Text _empty; // 현재 필터에 일치하는 유물이 없을 때의 안내다.
    private readonly List<ArtifactSlot> _slots = new(); // 카탈로그 순서의 원본 슬롯이다.
    private readonly List<ArtifactSlot> _visible = new(); // 필터를 통과한 슬롯만 배치한다.
    private ArtifactSlot _selected; // 잠금 여부와 관계없이 마지막으로 선택한 칸이다.
    private Filter _filter; // 펼친 목록에 적용 중인 필터다.
    private bool _expanded; // 한 줄 또는 세로 도감 모드다.
    private int _count; // 재사용하는 슬롯 중 이번 프로필에서 사용하는 수다.
    private float _width; // 접힌 모드의 페이지 이동 폭이다.
    private float _lift; // 접힌 위치에서 위로 확장한 높이다.
    private float _dragStart; // 로컬 좌표로 변환한 스와이프 시작점이다.
    private Vector2 _layoutSize; // 화면 크기가 실제로 변했을 때만 다시 배치한다.
    private Tween _slide; // 페이지를 정렬하는 짧은 이동이다.
    private Tween _expand; // 상단과 목록이 함께 움직이는 전환이다.

    private int Page => Mathf.Max(0, _slots.IndexOf(_selected)) / Columns;
    private int Pages => Mathf.Max(1, (_count + Columns - 1) / Columns);

    /// <summary>보유 효과와 도감 탐색·정렬 버튼을 도감 수명 동안 한 번만 구독한다.</summary>
    private void Awake()
    {
        _sortMenu.Initialize(SelectSortOrder, _scroll);
        _openEffects.onClick.AddListener(ShowEffects);
        _effectPanel.Initialize(ShowEffectArtifacts);
        _clearEffect.onClick.AddListener(ClearEffectFilter);
        _previous.onClick.AddListener(() => MovePage(-1));
        _next.onClick.AddListener(() => MovePage(1));
        _toggle.onClick.AddListener(ToggleCollection);
        for (int i = 0; i < _filters.Length; i++)
        {
            Filter filter = (Filter)i;
            _filters[i].onClick.AddListener(() => SelectFilter(filter));
        }
    }

    /// <summary>정렬 목록을 닫고 전환을 끝낸 뒤 합계를 열어 기존 위치와 필터를 보존한다.</summary>
    private void ShowEffects()
    {
        if (_expand != null && _expand.IsActive())
        {
            _expand.Complete();
        }
        if (_slide != null && _slide.IsActive())
        {
            _slide.Complete();
        }
        _scroll.StopMovement();
        _sortMenu.Close();
        _effectPanel.gameObject.SetActive(true);
    }

    /// <summary>능력치 행을 선택하면 미발견 유물까지 포함한 해당 효과의 목록을 펼친다.</summary>
    private void ShowEffectArtifacts(ArtifactEffectType type)
    {
        _effectPanel.Hide();
        _effectFilter = type;
        _effectLabel.text = ArtifactText.GetEffectName(type) + "  ×";
        _expanded = true;
        SelectFilter(Filter.All);
    }

    /// <summary>보유 상태 탭을 유지하면서 능력치 제한만 해제한다.</summary>
    private void ClearEffectFilter()
    {
        _effectFilter = null;
        SelectFilter(_filter);
    }

    /// <summary>효과를 공개해도 되는 미발견 유물까지 설정의 모든 효과를 확인한다.</summary>
    private bool MatchesEffect(ArtifactRuntime artifact)
    {
        if (!_effectFilter.HasValue)
        {
            return true;
        }
        if (artifact.Config.effects != null)
        {
            foreach (ArtifactEffect effect in artifact.Config.effects)
            {
                if (effect != null && effect.effectType == _effectFilter.Value)
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>메뉴를 다시 열면 마지막 선택이 있는 페이지를 보여 준다.</summary>
    private void OnEnable()
    {
        if (_count > 0)
        {
            SelectFilter(Filter.All);
        }
    }

    /// <summary>메뉴를 떠날 때 진행 중인 이동과 정렬 목록, 합계 화면, 효과 필터를 정리한다.</summary>
    private void OnDisable()
    {
        _slide?.Kill();
        _expand?.Kill();
        _sortMenu.Close();
        _expanded = false;
        _effectFilter = null;
        _effectPanel.Hide();
    }

    /// <summary>해상도나 안전 영역이 변경되면 페이지 너비와 행 높이를 갱신한다.</summary>
    private void OnRectTransformDimensionsChange()
    {
        if (_panel != null && _count > 0 && isActiveAndEnabled && _layoutSize != _panel.rect.size)
        {
            LayoutSlots();
        }
    }

    /// <summary>카탈로그 순서에 맞춰 기존 슬롯을 재사용하고 이전 프로필의 선택과 정렬을 초기화한다.</summary>
    public void InitializeCollection(IEnumerable<ArtifactRuntime> artifacts)
    {
        _effectPanel.Hide();
        _effectFilter = null;
        _sortMenu.Close();
        _sortOrder = ArtifactSortOrder.Catalog;
        _count = 0;
        _selected = null;
        _expanded = false;
        _filter = Filter.All;
        foreach (ArtifactRuntime artifact in artifacts)
        {
            if (_count == _slots.Count)
            {
                _slots.Add(Instantiate(_slotPrefab, _scroll.content));
            }
            ArtifactSlot slot = _slots[_count++];
            slot.SetArtifactSlot(artifact, SelectArtifact, _count);
            if (_selected == null && artifact.IsUnlocked)
            {
                _selected = slot;
            }
        }
    }

    /// <summary>도감 전체를 기준으로 수집 게이지와 보유 수, 효과 합계를 함께 갱신한다.</summary>
    public void RefreshCollection(ArtifactEffectSummary summary)
    {
        _effectPanel.UpdateValues(summary);
        int collected = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_slots[i].ArtifactRuntime.IsUnlocked)
            {
                collected++;
            }
        }
        _collectionGauge.SetProgress(collected, _count);
        _collectionCount.SetText("<color=#FFDB8F>{0}</color> <color=#A28AA2>/</color> <color=#E4D5E4>{1}</color>", collected, _count);
        SelectFilter(_expanded ? _filter : Filter.All);
    }

    /// <summary>새로 발견한 유물을 가리는 효과와 미획득 필터만 풀고 선택한다.</summary>
    public void FocusArtifact(int artifactId)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_slots[i].ArtifactRuntime.Id == artifactId)
            {
                _selected = _slots[i];
                if (!MatchesEffect(_selected.ArtifactRuntime))
                {
                    _effectFilter = null;
                }
                SelectFilter(_filter == Filter.Locked ? Filter.All : _filter);
                return;
            }
        }
    }

    /// <summary>다른 기준을 선택하면 새 목록의 첫 유물부터 보여 준다.</summary>
    private void SelectSortOrder(ArtifactSortOrder order)
    {
        _sortMenu.Close();
        if (!_expanded || order == _sortOrder || (_filter == Filter.Locked && ArtifactSorter.UsesRarity(order)))
        {
            return;
        }
        _sortOrder = order;
        if (_visible.Count > 0)
        {
            _selected = null;
        }
        SelectFilter(_filter);
    }

    /// <summary>필터를 통과한 슬롯만 정렬하고 원본 번호와 빈 결과의 이전 선택을 보존한다.</summary>
    private void SelectFilter(Filter filter)
    {
        _sortMenu.Close();
        _filter = filter;
        _header.SetActive(!_effectFilter.HasValue);
        _clearEffect.gameObject.SetActive(_effectFilter.HasValue);
        _visible.Clear();
        _matchingCount = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            ArtifactSlot slot = _slots[i];
            bool matches = i < _count && MatchesEffect(slot.ArtifactRuntime);
            if (matches)
            {
                _matchingCount++;
            }
            bool show = matches && (filter == Filter.All || slot.ArtifactRuntime.IsUnlocked == (filter == Filter.Owned));
            slot.gameObject.SetActive(show);
            if (show)
            {
                _visible.Add(slot);
            }
        }
        if (_expanded)
        {
            bool allowRarity = filter != Filter.Locked;
            ArtifactSortOrder order = !allowRarity && ArtifactSorter.UsesRarity(_sortOrder)
                ? ArtifactSortOrder.Catalog : _sortOrder;
            ArtifactSorter.Sort(_visible, order);
            _sortMenu.Refresh(order, allowRarity);
        }
        if (_visible.Count > 0 && !_visible.Contains(_selected))
        {
            _selected = _visible[0];
        }
        foreach (ArtifactSlot slot in _visible)
        {
            slot.RefreshSlot(slot == _selected);
        }
        _empty.gameObject.SetActive(_visible.Count == 0);
        if (_visible.Count == 0)
        {
            _info.ShowEmptyCollection("유물 도감");
            _empty.text = _effectFilter.HasValue ? "해당하는 유물이 없습니다" :
                filter == Filter.Locked ? "모든 유물을 발견했습니다" : "아직 발견한 유물이 없습니다";
        }
        else
        {
            _info.ShowArtifact(_selected.ArtifactRuntime);
        }
        for (int i = 0; i < _filters.Length; i++)
        {
            _filters[i].image.color = i == (int)filter ? Color.white : new Color32(133, 128, 154, 255);
        }
        LayoutSlots();
    }

    /// <summary>선택이 바뀐 두 칸과 상세 정보만 갱신한다.</summary>
    private void SelectArtifact(ArtifactSlot slot)
    {
        if (_selected == slot)
        {
            return;
        }
        if (_selected != null)
        {
            _selected.RefreshSlot(false);
        }
        _selected = slot;
        _selected.RefreshSlot(true);
        _info.ShowArtifact(slot.ArtifactRuntime);
    }

    /// <summary>페이지의 첫 칸을 선택하고 끝에서는 현재 페이지로 되돌린다.</summary>
    private void MovePage(int direction)
    {
        if (_expanded || _count == 0)
        {
            return;
        }
        int target = Mathf.Clamp(Page + direction, 0, Pages - 1);
        if (target != Page)
        {
            SelectArtifact(_slots[target * Columns]);
        }
        UpdatePageButtons();
        _slide?.Kill();
        _slide = _scroll.content.DOAnchorPosX(-target * _width, 0.2f).SetEase(Ease.OutCubic).SetUpdate(true);
    }

    /// <summary>끝 페이지 화살표와 현재 위치를 갱신한다.</summary>
    private void UpdatePageButtons()
    {
        _previous.interactable = Page > 0;
        _next.interactable = Page + 1 < Pages;
        _pageLabel.SetText("{0}  /  {1}", Page + 1, Pages);
    }

    /// <summary>접고 펼칠 때 필터를 풀고 원래 순서에서 선택한 유물로 복귀한다.</summary>
    private void ToggleCollection()
    {
        if (_expand != null && _expand.IsActive())
        {
            return;
        }
        if (_expanded)
        {
            _expand = DOTween.To(() => _lift, SetLift, 0f, 0.2f).SetUpdate(true).SetEase(Ease.InCubic)
                .OnComplete(CollapseCollection);
            return;
        }

        _expanded = true;
        SelectFilter(Filter.All);
        float target = _lift;
        SetLift(0f);
        _expand = DOTween.To(() => _lift, SetLift, target, 0.22f).SetUpdate(true).SetEase(Ease.OutCubic);
    }

    /// <summary>접은 후 원래 카탈로그 순서로 돌아가 선택한 칸이 있는 페이지를 연다.</summary>
    private void CollapseCollection()
    {
        _expand = null;
        _effectFilter = null;
        _expanded = false;
        SelectFilter(Filter.All);
    }

    /// <summary>전환 중에도 목록 하단은 메뉴 위에 고정하고 위쪽 상세 영역만 이동한다.</summary>
    private void SetLift(float height)
    {
        _lift = height;
        _panel.anchoredPosition = Vector2.up * height;
        float fraction = height / _layoutSize.y;
        _effectPanel.SetOffset(fraction, MaxLift);
        _shelf.anchorMin = new Vector2(0f, -fraction);
        RectTransform window = (RectTransform)transform;
        window.anchorMin = new Vector2(_expanded ? 0.055f : 0.085f, 0.056f - fraction);
    }

    /// <summary>펼치면 수집 현황 아래에 슬롯을 배치하고 효과별 결과 행 수에 맞게 높이를 조절한다.</summary>
    private void LayoutSlots()
    {
        _slide?.Kill();
        _expand?.Kill();
        _layoutSize = _panel.rect.size;
        float height = _layoutSize.y;
        if (height <= 0f || _layoutSize.x <= 0f)
        {
            return;
        }
        _scroll.StopMovement();
        _scroll.enabled = _expanded;
        _previous.gameObject.SetActive(!_expanded);
        _next.gameObject.SetActive(!_expanded);
        _pageLabel.gameObject.SetActive(!_expanded);
        _shelf.gameObject.SetActive(_expanded);
        _filters[0].transform.parent.gameObject.SetActive(_expanded);
        _progressRow.gameObject.SetActive(_expanded);
        _toggleLabel.text = _expanded ? "접기" : "펼치기";
        RectTransform window = (RectTransform)transform;
        window.anchorMax = _expanded ? new Vector2(0.945f, _progressRow.anchorMin.y) : new Vector2(0.915f, 0.37f);
        SetLift(0f);
        _width = window.rect.width;
        float cell = _width / Columns;
        float rowHeight = _expanded ? Mathf.Min(cell * 1.26f, height * 0.42f) : window.rect.height;
        int rows = (_visible.Count + Columns - 1) / Columns;
        if (_expanded)
        {
            // 필터를 바꿔도 버튼은 움직이지 않으며 긴 도감만 세로로 스크롤한다.
            int totalRows = (_matchingCount + Columns - 1) / Columns;
            float needed = totalRows * rowHeight - window.rect.height + height * 0.034f;
            SetLift(Mathf.Clamp(needed, height * 0.40f, height * MaxLift));
        }
        float side = Mathf.Min(cell * 0.92f, rowHeight * 0.76f);
        RectTransform content = _scroll.content;
        content.sizeDelta = _expanded ? new Vector2(_width, rows * rowHeight) : new Vector2(Pages * _width, rowHeight);
        for (int i = 0; i < _visible.Count; i++)
        {
            RectTransform item = (RectTransform)_visible[i].transform;
            int row = _expanded ? i / Columns : 0;
            int column = _expanded ? i % Columns : i;
            item.anchorMin = item.anchorMax = Vector2.up;
            item.sizeDelta = Vector2.one * side;
            item.anchoredPosition = new Vector2((column + 0.5f) * cell, -(row + 0.40f) * rowHeight);
        }
        float top = Mathf.Max(0, _visible.IndexOf(_selected)) / Columns * rowHeight;
        float scroll = Mathf.Clamp(top, 0f, Mathf.Max(0f, content.sizeDelta.y - window.rect.height));
        content.anchoredPosition = _expanded ? Vector2.up * scroll : Vector2.left * (Page * _width);
        UpdatePageButtons();
    }

    /// <summary>입력 좌표를 캔버스 배율과 무관한 페이지 좌표로 변환한다.</summary>
    private float GetLocalX(PointerEventData data)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
            data.position, data.pressEventCamera, out Vector2 point);
        return point.x;
    }

    /// <summary>접힌 상태에서만 페이지 이동의 시작점을 기록한다.</summary>
    public void OnBeginDrag(PointerEventData data)
    {
        if (!_expanded)
        {
            _slide?.Kill();
            _dragStart = GetLocalX(data);
        }
    }

    /// <summary>가로 드래그를 한 페이지 이내로 제한하고 펼친 상태는 세로 스크롤에 맡긴다.</summary>
    public void OnDrag(PointerEventData data)
    {
        if (!_expanded)
        {
            float delta = Mathf.Clamp(GetLocalX(data) - _dragStart, -_width, _width);
            float x = Mathf.Clamp(delta - Page * _width, -(Pages - 1) * _width, 0f);
            _scroll.content.anchoredPosition = Vector2.right * x;
        }
    }

    /// <summary>한 칸 너비의 절반을 넘겨 밀면 이웃 페이지로 이동한다.</summary>
    public void OnEndDrag(PointerEventData data)
    {
        if (!_expanded)
        {
            float delta = GetLocalX(data) - _dragStart;
            MovePage(Mathf.Abs(delta) < _width * 0.1f ? 0 : delta < 0f ? 1 : -1);
        }
    }
}

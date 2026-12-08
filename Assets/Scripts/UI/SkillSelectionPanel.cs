using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class SkillSelectionPanel : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float _moveDuration = 0.25f; // 패널을 내리거나 올리는 시간이다.
    [SerializeField, Min(0f)] private float _slideDistance; // 내릴 거리이며 0이면 패널 높이와 여백으로 계산한다.
    [SerializeField, Min(0f)] private float _bottomMargin = 24f; // 자동 이동 시 패널 위에 확보할 여백이다.
    [SerializeField] private Ease _downEase = Ease.InOutSine; // 선택 모드 진입 시 이동 곡선이다.
    [SerializeField] private Ease _upEase = Ease.OutCubic; // 장착 또는 취소 후 복귀 곡선이다.
    private RectTransform _panel; // 이동할 스킬 패널이다.
    private CanvasGroup _inputGroup; // 이동 중과 선택 중 패널 입력을 차단한다.
    private SkillManagement _management; // 선택 상태 이벤트 구독 대상이다.
    private Tween _moveTween; // 현재 진행 중인 이동 트윈이다.
    private Vector2 _defaultPosition; // 메뉴를 열었을 때의 기본 위치다.
    private bool _defaultInteractable; // 패널의 원래 상호작용 설정이다.
    private bool _defaultBlocksRaycasts; // 패널의 원래 레이캐스트 설정이다.
    private bool _isSelecting; // 현재 표시가 반영한 선택 모드다.

    /// <summary>
    /// 패널의 기본 위치와 입력 설정을 보관한다.
    /// </summary>
    private void Awake()
    {
        _panel = GetComponent<RectTransform>();
        _inputGroup = GetComponent<CanvasGroup>();
        _defaultPosition = _panel.anchoredPosition;
        _defaultInteractable = _inputGroup.interactable;
        _defaultBlocksRaycasts = _inputGroup.blocksRaycasts;
    }

    /// <summary>
    /// 스킬 메뉴를 열면 선택 상태를 구독하고 현재 상태를 즉시 반영한다.
    /// </summary>
    private void OnEnable()
    {
        _management = SkillManagement.Instance;
        if (_management != null)
        {
            _management.OnSelectionChanged += HandleSelectionChanged;
        }
        UpdatePanelPosition(false);
    }

    /// <summary>
    /// 선택 모드가 바뀐 경우에만 패널 이동을 시작한다.
    /// </summary>
    private void HandleSelectionChanged()
    {
        if (_isSelecting == _management.HasSelectedSkill)
        {
            return;
        }
        UpdatePanelPosition(true);
    }

    /// <summary>
    /// 선택 중에는 패널을 아래로 내리고 선택이 끝나면 원래 위치로 복귀한다.
    /// </summary>
    private void UpdatePanelPosition(bool animate)
    {
        _isSelecting = _management != null && _management.HasSelectedSkill;
        _moveTween?.Kill();
        _moveTween = null;
        float distance = _slideDistance > 0f ? _slideDistance : _panel.rect.height + _bottomMargin;
        Vector2 target = _defaultPosition + (_isSelecting ? Vector2.down * distance : Vector2.zero);
        _inputGroup.interactable = false;
        _inputGroup.blocksRaycasts = false;
        if (!animate)
        {
            _panel.anchoredPosition = target;
            RestorePanelInput();
            return;
        }
        _moveTween = _panel.DOAnchorPos(target, _moveDuration)
            .SetEase(_isSelecting ? _downEase : _upEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _moveTween = null;
                RestorePanelInput();
            });
    }

    /// <summary>
    /// 선택이 끝난 패널만 원래 입력 설정으로 복구한다.
    /// </summary>
    private void RestorePanelInput()
    {
        _inputGroup.interactable = !_isSelecting && _defaultInteractable;
        _inputGroup.blocksRaycasts = !_isSelecting && _defaultBlocksRaycasts;
    }

    /// <summary>
    /// 메뉴를 닫으면 구독과 이동을 종료하고 선택과 위치를 초기화한다.
    /// </summary>
    private void OnDisable()
    {
        if (_management != null)
        {
            _management.OnSelectionChanged -= HandleSelectionChanged;
            _management.CancelSelection();
        }
        _moveTween?.Kill();
        _moveTween = null;
        _isSelecting = false;
        _panel.anchoredPosition = _defaultPosition;
        RestorePanelInput();
    }
}

using UnityEngine;
using TMPro;
using DG.Tweening;

public class MenuButtonUI : MonoBehaviour
{
    [SerializeField] private RectTransform _visual; // 선택 시 움직일 버튼 내부 표시 영역이다.
    [SerializeField] private TMP_Text _label; // 메뉴 이름을 표시하고 선택 시 강조한다.
    [SerializeField] private Color _selectedLabelColor = new Color32(255, 218, 134, 255); // 선택된 메뉴의 이름 색상이다.
    [SerializeField] private GameObject _highlight; // 선택한 메뉴에만 표시하는 강조 오브젝트다.

    private Vector2 _defaultPosition; // 표시 영역의 기본 위치다.
    private Vector3 _defaultScale; // 표시 영역의 기본 크기다.
    private Color _defaultLabelColor; // 에디터에 지정한 기본 메뉴 이름 색상이다.
    private bool _initialized; // 기본 위치와 크기를 기록했는지 나타낸다.
    private bool _isSelected; // 현재 메뉴 선택 상태다.
    private Tween _positionTween; // 선택 위치 이동 트윈이다.
    private Tween _scaleTween; // 선택 크기 변경 트윈이다.
    private Tween _colorTween; // 메뉴 이름 색상 트윈이다.

    /// <summary>
    /// 기본 표시 상태를 저장하고 선택 강조를 초기화한다.
    /// </summary>
    private void Awake()
    {
        SetSelected(false, false);
    }

    /// <summary>
    /// 선택한 메뉴의 장식과 이름 색상을 갱신하고 아이콘의 위치와 크기를 조정한다.
    /// </summary>
    public void SetSelected(bool isSelected, bool animate = true)
    {
        if (!_initialized)
        {
            if (_visual != null)
            {
                _defaultPosition = _visual.anchoredPosition;
                _defaultScale = _visual.localScale;
            }
            if (_label != null)
            {
                _defaultLabelColor = _label.color;
            }
            _initialized = true;
        }
        _isSelected = isSelected;
        _positionTween?.Kill();
        _scaleTween?.Kill();
        _colorTween?.Kill();
        if (_highlight != null)
        {
            _highlight.SetActive(isSelected);
        }
        if (_visual != null)
        {
            Vector3 scale = _defaultScale * (isSelected ? 1.03f : 1f);
            Vector2 position = _defaultPosition + Vector2.up * (isSelected ? 2f : 0f);
            if (animate && isActiveAndEnabled)
            {
                _scaleTween = _visual.DOScale(scale, 0.15f).SetEase(Ease.OutQuad).SetUpdate(true);
                _positionTween = _visual.DOAnchorPos(position, 0.15f).SetUpdate(true);
            }
            else
            {
                _visual.localScale = scale;
                _visual.anchoredPosition = position;
            }
        }
        if (_label != null)
        {
            Color color = isSelected ? _selectedLabelColor : _defaultLabelColor;
            if (animate && isActiveAndEnabled)
            {
                _colorTween = _label.DOColor(color, 0.15f).SetUpdate(true);
            }
            else
            {
                _label.color = color;
            }
        }
    }

    /// <summary>
    /// 비활성화 시 진행 중인 트윈을 종료하고 현재 선택 표시를 확정한다.
    /// </summary>
    private void OnDisable()
    {
        SetSelected(_isSelected, false);
    }
}

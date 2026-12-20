using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class MenuButtonUI : MonoBehaviour
{
    [SerializeField] private RectTransform _visual; // 선택 시 움직일 버튼 내부 표시 영역이다.
    [SerializeField] private Image _icon; // 선택 여부에 따라 색상을 변경할 아이콘이다.
    [SerializeField] private GameObject _highlight; // 선택한 메뉴에만 표시하는 강조 오브젝트다.

    private Vector2 _defaultPosition; // 표시 영역의 기본 위치다.
    private Vector3 _defaultScale; // 표시 영역의 기본 크기다.
    private bool _initialized; // 기본 위치와 크기를 기록했는지 나타낸다.
    private bool _isSelected; // 현재 메뉴 선택 상태다.
    private Tween _positionTween; // 선택 위치 이동 트윈이다.
    private Tween _scaleTween; // 선택 크기 변경 트윈이다.
    private Tween _colorTween; // 선택 아이콘 색상 트윈이다.

    /// <summary>
    /// 기본 표시 상태를 저장하고 선택 강조를 초기화한다.
    /// </summary>
    private void Awake()
    {
        SetSelected(false, false);
    }

    /// <summary>
    /// 선택 여부에 맞춰 강조와 아이콘의 위치, 크기, 색상을 갱신한다.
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
            Vector3 scale = _defaultScale * (isSelected ? 1.05f : 1f);
            Vector2 position = _defaultPosition + Vector2.up * (isSelected ? 5f : 0f);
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
        if (_icon != null)
        {
            Color color = isSelected ? Color.white : Color.gray;
            if (animate && isActiveAndEnabled)
            {
                _colorTween = _icon.DOColor(color, 0.15f).SetUpdate(true);
            }
            else
            {
                _icon.color = color;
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

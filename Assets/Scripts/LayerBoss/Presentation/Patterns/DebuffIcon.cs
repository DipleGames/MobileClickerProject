using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>디버프의 남은 시간을 테두리로 표시하고 선택 중에만 설명을 펼친다.</summary>
public sealed class DebuffIcon : MonoBehaviour, IPointerDownHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image _symbol; // 패턴별 그림
    [SerializeField] private Image _timer; // 남은 시간만큼 채우는 테두리
    [SerializeField] private Sprite _fallback; // 아이콘이 아직 지정되지 않은 패턴의 경고 표시
    [SerializeField] private DebuffTooltip _tooltip; // 아이콘 오른쪽에 배치한 설명창
    private float _remainingSeconds; // 아이콘을 누른 순간 표시할 남은 시간

    public DebuffPattern Pattern { get; private set; } // 이 칸에 표시 중인 디버프
    public bool IsSelected => _tooltip.gameObject.activeSelf;

    /// <summary>칸을 재사용할 때 이전 설명을 감추고 새 효과의 그림과 시간을 적용한다.</summary>
    public void Show(DebuffPattern pattern, float seconds)
    {
        if (Pattern != pattern)
        {
            Pattern = pattern;
            _symbol.sprite = pattern.icon != null ? pattern.icon : _fallback;
            _tooltip.gameObject.SetActive(false);
        }

        SetRemaining(seconds);
        gameObject.SetActive(true);
    }

    /// <summary>테두리와 열려 있는 설명창에 같은 남은 시간을 반영한다.</summary>
    public void SetRemaining(float seconds)
    {
        _remainingSeconds = seconds;
        _timer.fillAmount = Pattern.duration > 0f ? seconds / Pattern.duration : 0f;
        if (IsSelected)
        {
            _tooltip.SetRemaining(seconds);
        }
    }

    /// <summary>현재 아이콘을 다시 누르면 선택을 풀고 다른 아이콘을 누르면 선택을 옮긴다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        eventData.Use();
        eventData.selectedObject = IsSelected ? null : gameObject;
    }

    /// <summary>현재 칸의 효과 설명을 연다.</summary>
    public void OnSelect(BaseEventData eventData)
    {
        _tooltip.Show(Pattern, _remainingSeconds);
    }

    /// <summary>다른 UI나 전투 영역을 누르면 원래 입력을 가로채지 않고 설명만 닫는다.</summary>
    public void OnDeselect(BaseEventData eventData)
    {
        _tooltip.gameObject.SetActive(false);
    }

    /// <summary>효과가 끝나거나 전투 화면이 닫히면 이 칸의 선택과 설명을 정리한다.</summary>
    private void OnDisable()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        _tooltip.gameObject.SetActive(false);
    }
}

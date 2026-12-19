using UnityEngine;
using UnityEngine.EventSystems;

public class SkillSlotInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISubmitHandler
{
    [SerializeField] private SkillExecutor _executor; // 입력을 전달할 슬롯 담당이다.
    [SerializeField, Min(0.1f)] private float _holdDuration = 0.6f; // 해제까지 길게 누를 시간이다.
    private bool _pressed; // 슬롯 안에서 누르고 있는지 나타낸다.
    private bool _longPressHandled; // 길게 누르기 처리를 마쳤는지 나타낸다.
    private float _pressedAt; // 누르기 시작한 실제 시간이다.
    private int _pointerId; // 최초 입력 포인터 ID다.
    private SkillRuntime _selectionAtPress; // 누르기 시작할 때의 장착 대상이다.

    public float HoldProgress => _pressed && _selectionAtPress == null ? Mathf.Clamp01((Time.unscaledTime - _pressedAt) / _holdDuration) : 0f;

    /// <summary>
    /// 왼쪽 클릭 또는 터치의 시작 시점과 장착 선택 상태를 기록한다.
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (_pressed || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }
        _pressed = true;
        _longPressHandled = false;
        _pointerId = eventData.pointerId;
        _pressedAt = Time.unscaledTime;
        _selectionAtPress = SkillManagement.Instance.SelectedSkill;
    }

    /// <summary>
    /// 같은 선택 상태에서 짧게 누른 경우에만 사용 또는 장착을 요청한다.
    /// </summary>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_pressed || eventData.pointerId != _pointerId)
        {
            return;
        }
        bool longPress = _longPressHandled || (_selectionAtPress == null && Time.unscaledTime - _pressedAt >= _holdDuration);
        bool sameSelection = SkillManagement.Instance.SelectedSkill == _selectionAtPress;
        _pressed = false;
        if (sameSelection && longPress && !_longPressHandled)
        {
            _executor.UnequipSkill();
        }
        else if (sameSelection && !longPress)
        {
            _executor.HandleSkillSlotClicked();
        }
    }

    /// <summary>
    /// 누르기를 유지한 시간이 충분하면 사용 요청 없이 장착 해제를 요청한다.
    /// </summary>
    private void Update()
    {
        if (!_pressed || _longPressHandled || _selectionAtPress != null)
        {
            return;
        }
        if (SkillManagement.Instance.SelectedSkill != _selectionAtPress)
        {
            _pressed = false;
            return;
        }
        if (Time.unscaledTime - _pressedAt >= _holdDuration)
        {
            _longPressHandled = true;
            _executor.UnequipSkill();
        }
    }

    /// <summary>
    /// 포인터가 슬롯을 벗어나면 누르기를 취소한다.
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        if (eventData.pointerId == _pointerId)
        {
            _pressed = false;
        }
    }

    /// <summary>
    /// 키보드 제출 입력을 짧은 슬롯 선택으로 처리한다.
    /// </summary>
    public void OnSubmit(BaseEventData eventData)
    {
        _executor.HandleSkillSlotClicked();
    }

    /// <summary>
    /// 비활성화 시 남아 있는 누르기 상태를 취소한다.
    /// </summary>
    private void OnDisable()
    {
        _pressed = false;
    }
}

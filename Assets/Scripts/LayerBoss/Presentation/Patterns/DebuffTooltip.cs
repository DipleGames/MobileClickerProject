using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>선택한 아이콘 옆에 현재 효과와 남은 시간을 표시한다.</summary>
public sealed class DebuffTooltip : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private TMP_Text _title; // 패턴의 표시 이름
    [SerializeField] private TMP_Text _description; // 실제 설정 수치를 반영한 설명
    [SerializeField] private TMP_Text _time; // 아군 전투 시간 기준의 남은 초
    private int _lastTenths = -1; // 마지막으로 표시한 0.1초 단위 값

    /// <summary>선택할 때만 효과 설명을 만들고 첫 시간 값을 바로 표시한다.</summary>
    public void Show(DebuffPattern pattern, float seconds)
    {
        _title.text = pattern.displayName;
        _description.text = pattern.GetDescription();
        SetRemaining(seconds);
        gameObject.SetActive(true);
    }

    /// <summary>남은 시간을 0.1초 단위로 올림하고 숫자가 달라질 때만 갱신한다.</summary>
    public void SetRemaining(float seconds)
    {
        int tenths = Mathf.CeilToInt(seconds * 10f);
        if (_lastTenths == tenths)
        {
            return;
        }

        _lastTenths = tenths;
        _time.SetText("남은 시간 {0:1}초", tenths * 0.1f);
    }

    /// <summary>설명 본문을 누른 입력이 부모 아이콘을 다시 누른 것으로 처리되지 않게 한다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        eventData.Use();
    }
}

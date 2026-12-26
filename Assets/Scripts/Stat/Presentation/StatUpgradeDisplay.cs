using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>강화 목록의 현재값, 예상값과 실제 구매 비용을 각 열에 표시한다.</summary>
public sealed class StatUpgradeDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text _title; // 강화할 능력치 이름이다.
    [SerializeField] private TMP_Text _level; // 유효 단계와 일괄 구매 시 오를 단계다.
    [SerializeField] private TMP_Text _current; // 강화 전 수치다.
    [SerializeField] private TMP_Text _next; // 구매 가능한 수량을 반영한 예상값이다.
    [SerializeField] private GameObject _arrow; // 다음 단계가 있을 때만 표시하는 화살표다.
    [SerializeField] private Button _button; // 구매 요청을 받는 비용 버튼이다.
    [SerializeField] private TMP_Text _cost; // 실제 가격 또는 골드 부족 안내다.
    [SerializeField] private GameObject _coin; // 구매 금액 앞의 골드 아이콘이다.
    [SerializeField] private GameObject _complete; // 강화가 끝난 버튼의 중앙 표시다.

    public Button ActionButton => _button;

    /// <summary>선택한 강화 단위의 견적과 단계 상한을 표시하고 구매 불가 시 입력을 막는다.</summary>
    public void SetStatDisplay(string title, int level, int limit, string current, string next, int gain, string cost, bool interactable)
    {
        bool complete = next == null;
        _title.text = title;
        string progress = limit > 0 ? $"{level}/{limit}" : $"Lv.{level}";
        _level.text = gain > 0 ? $"{progress}  <color=#81F6D9>+{gain}</color>" : progress;
        _current.text = current;
        _next.text = next ?? string.Empty;
        _arrow.SetActive(!complete);
        _button.interactable = interactable && !complete;
        _cost.gameObject.SetActive(!complete);
        _coin.SetActive(!complete);
        _complete.SetActive(complete);
        _cost.text = interactable ? cost : $"<color=#FFA79B>{cost}</color>";
    }
}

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

    private string _price; // 잔액이 회복되면 원래 비용 문구로 복원한다.
    private bool _shortage; // 잔액 변동마다 텍스트를 다시 만들지 않도록 표시 상태를 기억한다.

    public Button ActionButton => _button;

    /// <summary>단계 상한과 가격을 갱신하고 기존 견적 기준의 버튼 입력 여부를 유지한다.</summary>
    public void SetStatDisplay(string title, int level, int limit, string current, string next,
        int gain, string cost, bool interactable, bool shortage)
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
        SetGoldShortage(shortage, cost);
    }

    /// <summary>가격을 남긴 채 부족 문구와 배경색만 바꾼다. 1회 강화의 기존 실패음과 클릭 처리는 유지한다.</summary>
    public void SetGoldShortage(bool shortage, string price = null)
    {
        if (_shortage == shortage && (price == null || price == _price))
        {
            return;
        }
        _price = price ?? _price;
        _shortage = shortage;
        _button.targetGraphic.color = shortage ? new Color32(117, 137, 177, 255) : Color.white;
        _cost.text = shortage
            ? $"<color=#E3DDEA>{_price}</color>\n<size=90%><color=#FFAC97>골드 부족</color></size>"
            : _price;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>강화 목록의 현재값, 예상값과 실제 구매 비용을 각 열에 표시한다.</summary>
public sealed class StatUpgradeDisplay : MonoBehaviour
{
    private const int SingleDigitWidth = 56; // 한 자리 각인 레벨과 좌우 여백을 포함한 배지 폭이다.
    private const int DigitWidth = 14; // 숫자 한 자리마다 추가할 폭이다.
    private const int MaxBadgeWidth = 98; // 치명타 피해와 정령 공격력 이름이 표시될 공간을 남긴다.

    [SerializeField] private TMP_Text _title; // 강화할 능력치 이름이다.
    [SerializeField] private LayoutElement _imprintLayout; // 이름 옆에 각인 레벨 자릿수만큼 공간을 확보한다.
    [SerializeField] private TMP_Text _imprintLevel; // 배지에 표시할 영구 추가 레벨이다.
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

    /// <summary>영구 레벨의 자릿수에 맞춰 배지 폭을 조절하고 각인이 없으면 이름에 전체 폭을 돌려준다.</summary>
    private void UpdateImprintBadge(int imprintLevel)
    {
        bool hasImprint = imprintLevel > 0;
        _imprintLayout.gameObject.SetActive(hasImprint);
        if (!hasImprint)
        {
            return;
        }

        // 네 자리까지는 패널을 넓히고 그 이후에는 배지 안에서 글자 크기를 조절한다.
        string digits = imprintLevel.ToString();
        int width = SingleDigitWidth + (digits.Length - 1) * DigitWidth;
        _imprintLayout.minWidth = Mathf.Min(width, MaxBadgeWidth);
        _imprintLevel.text = $"+{digits}";
    }

    /// <summary>자릿수에 맞춘 각인 배지와 일반 강화 단계를 표시하고 다음 수치와 구매 가능 여부를 갱신한다.</summary>
    public void SetStatDisplay(string title, int level, int limit, int imprintLevel,
        string current, string next, int gain, string cost, bool interactable, bool shortage)
    {
        _title.text = title;
        UpdateImprintBadge(imprintLevel);

        // 이번에 구매할 단계는 일반 레벨 옆에만 표시한다.
        string progress = limit > 0 ? $"{level}/{limit}" : $"Lv.{level}";
        _level.text = gain > 0 ? $"{progress}  <color=#81F6D9>+{gain}</color>" : progress;
        _current.text = current;
        _next.text = next ?? string.Empty;

        bool complete = next == null;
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

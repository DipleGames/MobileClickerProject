using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class MonsterView : MonoBehaviour
{
    [FormerlySerializedAs("_monsterHP_Slider")]
    [SerializeField] private Slider _monsterHPSlider;
    [SerializeField] private TextMeshProUGUI[] _curseCounters; // 저주 종류 순서로 연결한 아이콘의 숫자다.

    /// <summary>저주 수치가 0이면 아이콘 전체를 숨기고 이외에는 숫자를 갱신한다.</summary>
    public void UpdateCurse(int index, int value)
    {
        TextMeshProUGUI label = _curseCounters[index];
        label.transform.parent.gameObject.SetActive(value > 0);
        if (value > 0)
        {
            label.SetText("{0:0}", value);
        }
    }

    /// <summary>
    /// 배정밀도로 계산한 체력 비율만 슬라이더의 단정밀도 값으로 변환한다.
    /// </summary>
    public void UpdateMonsterHP(double currentHP, double monsterHP)
    {
        _monsterHPSlider.value = monsterHP > 0d ? (float)(currentHP / monsterHP) : 0f;
    }
}

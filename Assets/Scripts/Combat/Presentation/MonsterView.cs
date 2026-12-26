using BreakInfinity;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class MonsterView : MonoBehaviour
{
    [FormerlySerializedAs("_monsterHP_Slider")]
    [SerializeField] private Slider _monsterHPSlider;
    [SerializeField] private TextMeshProUGUI[] _curseCounters; // 저주 종류 순서로 연결한 아이콘의 숫자다.

    private Monster _monster; // 스테이지가 바뀌어도 같은 몬스터 컴포넌트가 새 전투 대상을 맡는다.

    /// <summary>첫 전투 전에 체력과 저주 표시를 전투 대상에 연결한다.</summary>
    private void Awake()
    {
        _monster = StageManager.Instance.CurrentMonster;
        _monster.HealthChanged += UpdateMonsterHP;
        _monster.Curses.CounterChanged += UpdateCurse;
        _monster.Curses.MarkTriggered += HandleMarkTriggered;
    }

    /// <summary>씬을 떠날 때 전투 대상의 표시 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        if (_monster != null)
        {
            _monster.HealthChanged -= UpdateMonsterHP;
            _monster.Curses.CounterChanged -= UpdateCurse;
            _monster.Curses.MarkTriggered -= HandleMarkTriggered;
        }
    }

    /// <summary>낙인이 터진 몬스터의 시전 위치에서 폭발 연출을 재생한다.</summary>
    private void HandleMarkTriggered(CurseEffect effect)
    {
        SkillEffectPlayer.PlayCurseTrigger(effect, _monster);
    }

    /// <summary>저주 수치가 0이면 아이콘 전체를 숨기고 이외에는 숫자를 갱신한다.</summary>
    private void UpdateCurse(int index, int value)
    {
        TextMeshProUGUI label = _curseCounters[index];
        label.transform.parent.gameObject.SetActive(value > 0);
        if (value > 0)
        {
            label.SetText("{0:0}", value);
        }
    }

    /// <summary>
    /// 큰 수로 나눈 체력 비율만 슬라이더 값으로 변환한다.
    /// </summary>
    private void UpdateMonsterHP(BigDouble currentHP, BigDouble monsterHP)
    {
        _monsterHPSlider.value = monsterHP > 0d ? (float)(currentHP / monsterHP).ToDouble() : 0f;
    }
}

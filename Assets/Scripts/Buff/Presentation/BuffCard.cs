using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>하나의 축복 설정과 광고 준비 또는 적용 상태를 카드에 표시한다.</summary>
public sealed class BuffCard : MonoBehaviour
{
    [SerializeField] private Image _icon; // 축복의 고유 아이콘이다.
    [SerializeField] private TMP_Text _name; // 축복 이름이다.
    [SerializeField] private TMP_Text _effect; // 배율과 적용 대상을 표시한다.
    [SerializeField] private Button _watch; // 광고 요청 또는 재시도 버튼이다.
    [SerializeField] private TMP_Text _action; // 광고 상태에 맞춰 바뀌는 문구다.
    [SerializeField] private GameObject _active; // 적용 중 표시와 남은 시간 묶음이다.
    [SerializeField] private TMP_Text _time; // 남은 실제 시간을 분과 초로 표시한다.
    [SerializeField] private Image _frame; // 활성 여부에 따라 배경을 바꾼다.
    [SerializeField] private Sprite _idleFrame; // 광고를 볼 수 있는 기본 카드다.
    [SerializeField] private Sprite _activeFrame; // 적용 중인 청록색 카드다.

    /// <summary>효과 이름에 배율이나 쿨타임 증감률을 붙이고 개별 지속 시간과 시청 요청을 연결한다.</summary>
    public void Initialize(BuffConfig config, bool commonDuration, UnityEngine.Events.UnityAction request)
    {
        _icon.sprite = config.icon;
        _name.text = config.buffName;
        double multiplier = config.multiplier;
        string effect = config.buffType == BuffType.SkillCooldown
            ? $"{config.description} {(multiplier - 1) * 100:+0.##;-0.##;0}%"
            : $"{config.description} ×{multiplier:G7}";
        _effect.text = commonDuration ? effect : $"{effect} · {config.durationSeconds / 60f:0.#}분";
        _watch.onClick.AddListener(request);
    }

    /// <summary>적용된 카드에만 타이머를 보이고 광고 입력을 숨긴다.</summary>
    public void ShowState(bool active, string label, bool available)
    {
        _frame.sprite = active ? _activeFrame : _idleFrame;
        _effect.color = active ? new Color32(129, 246, 217, 255) : new Color32(197, 195, 218, 255);
        _active.SetActive(active);
        _watch.gameObject.SetActive(!active);
        _watch.interactable = !active && available;
        _action.text = label;
    }

    /// <summary>표시할 초가 바뀐 시점에만 남은 시간을 갱신한다.</summary>
    public void ShowTime(int seconds)
    {
        _time.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
}

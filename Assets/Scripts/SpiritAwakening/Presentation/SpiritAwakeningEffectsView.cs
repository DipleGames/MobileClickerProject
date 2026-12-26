using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>각성 단계별 일반 공격 보너스와 특수 기능을 실제 진행도나 외형 변경 없이 조회한다.</summary>
public sealed class SpiritAwakeningEffectsView : MonoBehaviour
{
    [SerializeField] private Button _close; // 성소로 돌아가는 버튼이다.
    [SerializeField] private TMP_Text _current; // 현재 단계와 조회하는 단계의 관계를 표시한다.
    [SerializeField] private Button[] _grades; // 1단계부터 순서대로 배치한 조회 버튼이다.
    [SerializeField] private RectTransform _marker; // 선택한 단계 아래에서 이동하는 표시다.
    [SerializeField] private TMP_Text _attack; // 현재와 조회 단계의 일반 공격 총 증가율을 비교한다.
    [SerializeField] private Image _featureIcon; // 조회 중인 단계의 기능 아이콘이다.
    [SerializeField] private Sprite _placeholderIcon; // 아직 등록된 아이콘이 없을 때 쓰는 공용 장식이다.
    [SerializeField] private TMP_Text _featureName; // 특수 기능에 지정한 표시 이름이다.
    [SerializeField] private TMP_Text _feature; // 선택한 단계의 특수 기능 또는 준비 상태다.
    [SerializeField] private Color _selectedColor; // 조회 중인 단계의 테두리 강조색이다.
    [SerializeField] private Color _reachedColor; // 달성한 단계의 버튼 배경색이다.
    [SerializeField] private Color _lockedColor; // 도달하지 않은 단계의 버튼 배경색이다.

    private TMP_Text[] _numbers; // 단계 선택 시 강조색을 바꿀 숫자 레이블이다.
    private SpiritAwakeningManager _awakening; // 성소에서 전달한 현재 프로필의 각성 상태다.

    /// <summary>첫 표시 때 숫자 레이블을 찾고 각 버튼에 해당 단계 조회를 한 번씩 연결한다.</summary>
    private void Awake()
    {
        _numbers = new TMP_Text[_grades.Length];
        _close.onClick.AddListener(HidePanel);
        for (int i = 0; i < _grades.Length; i++)
        {
            _numbers[i] = _grades[i].GetComponentInChildren<TMP_Text>(true);
            int grade = i + 1;
            _grades[i].onClick.AddListener(() => ShowGrade(grade));
        }
    }

    /// <summary>현재 단계부터 열고 기본 정령은 첫 각성 단계의 변화를 표시한다.</summary>
    public void ShowPanel(SpiritAwakeningManager awakening)
    {
        _awakening = awakening;
        gameObject.SetActive(true);
        ShowGrade(Mathf.Max(1, awakening.CurrentGrade));
    }

    /// <summary>성소로 복귀하거나 메뉴를 닫을 때 단계 조회를 끝낸다.</summary>
    public void HidePanel()
    {
        gameObject.SetActive(false);
        _awakening = null;
    }

    /// <summary>실제 성장 상태를 변경하지 않고 선택 단계의 공격 보너스와 특수 기능을 표시한다.</summary>
    private void ShowGrade(int grade)
    {
        int current = _awakening.CurrentGrade;
        HighlightGrade(grade, current);
        ShowAttackComparison(grade, current);
        ShowFeature(_awakening.Effects.GetFeature(grade));
    }

    /// <summary>달성한 단계와 미달성 단계를 구분하고 선택한 숫자 아래로 별을 옮긴다.</summary>
    private void HighlightGrade(int grade, int current)
    {
        for (int i = 0; i < _grades.Length; i++)
        {
            bool selected = i + 1 == grade;
            bool reached = i + 1 <= current;
            Button button = _grades[i];
            button.image.color = selected ? _selectedColor : reached ? _reachedColor : _lockedColor;
            button.transform.localScale = selected ? Vector3.one * 1.1f : Vector3.one;
            _numbers[i].color = selected ? new Color32(140, 255, 245, 255) :
                reached ? new Color32(255, 228, 161, 255) : new Color32(161, 155, 183, 255);
        }

        RectTransform target = _grades[grade - 1].image.rectTransform;
        float center = (target.anchorMin.x + target.anchorMax.x) * 0.5f;
        _marker.anchorMin = new Vector2(center, _marker.anchorMin.y);
        _marker.anchorMax = new Vector2(center, _marker.anchorMax.y);
    }

    /// <summary>현재 단계는 적용 수치만 표시하고, 다른 단계는 단계와 총 증가율을 각각 화살표로 비교한다.</summary>
    private void ShowAttackComparison(int grade, int current)
    {
        float applied = _awakening.Effects.GetBonusPercent(current);
        if (current == grade)
        {
            _current.text = $"현재 {current}단계";
            _attack.text = $"<color=#91FFF1>+{applied:0.##}%</color>";
            return;
        }

        float preview = _awakening.Effects.GetBonusPercent(grade);
        _current.text = $"{current}단계  <color=#B3C6D9>→</color>  <color=#91FFF1>{grade}단계</color>";
        _attack.text = $"<color=#DECFB5>+{applied:0.##}%</color>   →   <color=#91FFF1>+{preview:0.##}%</color>";
    }

    /// <summary>등록된 기능만 소개하고 미구현 단계에서는 공용 아이콘과 준비 문구를 표시한다.</summary>
    private void ShowFeature(SpiritAwakeningFeature feature)
    {
        _featureIcon.sprite = feature != null && feature.Icon != null ? feature.Icon : _placeholderIcon;
        _featureName.text = feature != null && !string.IsNullOrWhiteSpace(feature.DisplayName)
            ? feature.DisplayName : "특수 효과";
        _feature.text = feature != null && !string.IsNullOrWhiteSpace(feature.Description)
            ? feature.Description : "준비 중";
    }
}

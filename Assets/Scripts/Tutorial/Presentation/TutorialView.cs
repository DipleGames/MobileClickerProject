using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>정령의 한 줄 안내와 결과 명패를 표시한다. 건너뛰기 버튼만 입력을 받는다.</summary>
public sealed class TutorialView : MonoBehaviour
{
    [SerializeField] private RectTransform _content; // HUD와 같은 크기의 표시 영역
    [SerializeField] private TutorialSpotlight _spotlight; // 실제 대상에 맞추는 강조 영역
    [SerializeField] private TutorialPointer _pointer; // 터치할 위치를 가리키는 손가락
    [SerializeField] private RectTransform _dialogue; // 정령과 문구가 담긴 안내창
    [SerializeField] private TMP_Text _message; // 현재 행동과 가격 안내
    [SerializeField] private Button _skip; // 현재 계정에서 안내 종료
    [SerializeField] private TMP_Text _skipLabel; // 저장 실패 시 로비로 돌아갈 버튼 문구
    [SerializeField] private RectTransform _result; // 강화와 최종 돌파 명패
    [SerializeField] private TMP_Text _headline; // 명패의 제목
    [SerializeField] private RectTransform _divider; // 실전 돌입 때 중심에서 양옆으로 열리는 금선
    [SerializeField] private TMP_Text _detail; // 강화 수치 또는 완료 문구
    private readonly Vector3[] _corners = new Vector3[4]; // 매 프레임 재사용하는 화면 좌표
    private TutorialStepDefinition _entry; // 현재 표시 설정
    private RectTransform _target; // 지금 강조하는 실제 조작 영역

    private bool _placementDirty; // 단계 또는 안전 영역이 바뀐 프레임에만 안내 위치를 계산한다.

    internal Button SkipButton => _skip;

    /// <summary>입력 대상과 문구를 연결하고 두 줄 설명도 정령 창 안에 맞춘다.</summary>
    internal void Show(TutorialStepDefinition entry, RectTransform target, string message, string detail)
    {
        bool result = entry.step is TutorialStep.UpgradeResult or TutorialStep.Finish;
        if (!result && target == null)
        {
            Hide();
            return;
        }
        _placementDirty = true;
        _target = target;
        _entry = entry;
        _content.gameObject.SetActive(true);
        _dialogue.gameObject.SetActive(!result);
        _result.gameObject.SetActive(result);
        _pointer.SetRingVisible(entry.step is TutorialStep.Attack or TutorialStep.SecondAttack or TutorialStep.ChooseSlot or TutorialStep.Cast);
        _pointer.gameObject.SetActive(entry.pointer && target != null);
        _skip.gameObject.SetActive(entry.step != TutorialStep.Finish);
        if (result)
        {
            _headline.text = message;
            _detail.text = detail;
        }
        else
        {
            _message.fontSizeMax = message.Contains("\n") ? 34f : 45f;
            _message.text = message;
        }
        RectTransform label = result ? _result : _dialogue;
        label.anchorMin = label.anchorMax = new Vector2(0.5f, 1f - entry.height);
    }

    /// <summary>안전 영역이나 해상도가 바뀌면 다음 프레임 배치에 반영한다.</summary>
    private void OnRectTransformDimensionsChange()
    {
        _placementDirty = true;
    }

    /// <summary>단계와 화면 크기가 바뀐 경우에만 전투 배경 또는 현재 버튼에 손가락을 맞춘다.</summary>
    private void LateUpdate()
    {
        if (!_placementDirty || _entry == null)
        {
            return;
        }
        _placementDirty = false;
        if (_target == null)
        {
            _spotlight.SetFocus(default, _entry.dim, false);
            return;
        }
        if (_entry.step is TutorialStep.Attack or TutorialStep.SecondAttack)
        {
            // 전투 영역은 넓게 열어 두고 몬스터와 용사가 없는 왼쪽 배경에 손끝을 놓는다.
            Rect bounds = _content.rect;
            Rect field = Rect.MinMaxRect(bounds.xMin, bounds.yMin + bounds.height * 0.2f,
                bounds.xMax, bounds.yMax - 286f);
            _spotlight.SetFocus(field, _entry.dim, false);
            _pointer.rectTransform.anchoredPosition = Rect.NormalizedToPoint(bounds, new Vector2(0.25f, 0.66f));
            _pointer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 31f);
            return;
        }
        _target.GetWorldCorners(_corners);
        Vector2 min = _content.InverseTransformPoint(_corners[0]);
        Vector2 max = min;
        for (int i = 1; i < _corners.Length; i++)
        {
            Vector2 point = _content.InverseTransformPoint(_corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        const float pad = 7f;
        Rect focus = Rect.MinMaxRect(min.x - pad, min.y - pad, max.x + pad, max.y + pad);
        _spotlight.SetFocus(focus, _entry.dim, true);
        if (!_entry.pointer)
        {
            return;
        }
        bool bottom = min.y < _content.rect.yMin + 165f;
        float x = max.x - Mathf.Min(34f, focus.width * 0.24f);
        float y = bottom ? max.y - 30f : min.y + 12f;
        float angle = bottom ? 126f : x > 290f ? -31f : 31f;
        if (_entry.step == TutorialStep.ChooseSlot)
        {
            x = Mathf.Lerp(min.x, max.x, 0.42f);
            angle = 31f;
        }
        if (_entry.step == TutorialStep.Upgrade)
        {
            angle = 31f;
            // 손끝을 버튼 하단에 두고 손목이 가장 커질 때도 안전 영역 안에 남긴다.
            Rect hand = _pointer.rectTransform.rect;
            Vector2 wrist = Quaternion.Euler(0f, 0f, angle) * new Vector3(hand.xMax, hand.yMin);
            x = Mathf.Min(Mathf.Lerp(min.x, max.x, 0.7f), _content.rect.xMax - wrist.x - 4f);
            y = min.y + 7f;
        }
        _pointer.rectTransform.anchoredPosition = new Vector2(x, y);
        _pointer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>훈련 동작이 재생되는 동안에도 건너뛰기 버튼을 유지한다.</summary>
    internal void ShowSkipOnly()
    {
        _entry = null;
        _target = null;
        _content.gameObject.SetActive(true);
        _dialogue.gameObject.SetActive(false);
        _result.gameObject.SetActive(false);
        _pointer.gameObject.SetActive(false);
        _skip.gameObject.SetActive(true);
        _spotlight.SetFocus(default, 0f, false);
    }

    /// <summary>저장 실패 시 전환용 제목 효과를 초기화하고 로비 복귀를 안내한다.</summary>
    internal void ShowSaveFailure()
    {
        ShowSkipOnly();
        _spotlight.SetFocus(default, 0.7f, false);
        _result.gameObject.SetActive(true);
        _result.anchorMin = _result.anchorMax = new Vector2(0.5f, 0.5f);
        _headline.characterSpacing = 0f;
        _headline.text = "저장 실패";
        _detail.text = "로비에서 저장 상태를 확인해 줘.";
        _skipLabel.text = "로비로 돌아가기";
    }

    /// <summary>실전 돌입 제목이 안착하면 금선을 양옆으로 펼치며 훈련 완료 문구를 드러낸다.</summary>
    internal void AnimateFinish(float progress)
    {
        float impact = Mathf.Pow(1f - Mathf.Clamp01(progress * 4f), 3f);
        _result.localScale = Vector3.one * (1f + impact * 0.25f);
        _headline.characterSpacing = 8f + impact * 30f;
        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.38f, progress));
        _divider.localScale = new Vector3(reveal, 1f, 1f);
        _detail.alpha = reveal;
    }

    /// <summary>씬 전환을 시작하면 모든 안내와 입력 대상을 해제한다.</summary>
    internal void Hide()
    {
        _entry = null;
        _target = null;
        _content.gameObject.SetActive(false);
    }
}

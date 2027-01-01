using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>해금 그림과 문구를 공개하고 아이콘을 실제 HUD 위치까지 이동한다.</summary>
public sealed class ContentUnlockView : MonoBehaviour
{
    [SerializeField] private Image _shade; // 계층 입구가 열릴 때부터 뒤쪽 터치를 막는 전체 화면이다.
    [SerializeField] private Image _background; // 콘텐츠별 배경 그림이다.
    [SerializeField] private TMP_Text _milestone; // 해금 조건을 달성한 시점이다.
    [SerializeField] private TMP_Text _title; // 새로 열린 콘텐츠 이름이다.
    [SerializeField] private TMP_Text _description; // 해금 효과를 설명한다.
    [SerializeField] private Image _icon; // 중앙에서 실제 버튼까지 이동하는 아이콘 복제본이다.
    [SerializeField] private ContentUnlockEffects _effects; // 광륜과 별빛 및 비행 궤적을 그린다.

    private const float RevealTime = 1.05f; // 중앙 아이콘이 빛나는 시각이다.
    private const float FlightTime = 4.52f; // 설명을 읽은 후 아이콘을 보내는 시각이다.
    private const float ArrivalTime = 5.6f; // 실제 버튼을 공개하는 시각이다.
    private const float Duration = 6.28f; // 도착 섬광을 포함한 연출 길이다.

    /// <summary>이미 그려진 루트의 터치 차단을 즉시 켜고 입구가 열릴 때까지 나머지 연출을 숨긴다.</summary>
    private void OnEnable()
    {
        _shade.raycastTarget = true;
        _background.enabled = false;
        _icon.enabled = false;
        _title.alpha = 0f;
        _milestone.alpha = 0f;
        _description.alpha = 0f;
        _effects.enabled = false;
    }

    /// <summary>연출 종료나 중단 시 루트의 어두운 배경을 지우고 전투 입력을 돌려준다.</summary>
    private void OnDisable()
    {
        _shade.raycastTarget = false;
        _shade.color = Color.clear;
    }

    /// <summary>일시정지 중에도 프레임 시간에 맞춰 등장·비행·버튼 공개를 한 번씩 진행한다.</summary>
    internal IEnumerator Play(ContentUnlockNotice notice, string milestone, GameObject entry)
    {
        _background.sprite = notice.background;
        _background.enabled = notice.background != null;
        _milestone.text = milestone;
        _title.text = notice.title;
        _description.text = notice.description;
        _icon.sprite = notice.destination.sprite;
        _icon.enabled = true;
        _effects.enabled = true;
        bool revealed = false;
        bool arrived = false;
        for (float time = 0f; time < Duration; time += Time.unscaledDeltaTime)
        {
            if (entry == null || notice.destination == null)
            {
                yield break;
            }
            if (!revealed && time >= RevealTime)
            {
                revealed = true;
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.ArtifactUnlock);
            }
            if (!arrived && time >= ArrivalTime)
            {
                arrived = true;
                entry.SetActive(true);
                _icon.enabled = false;
                AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
            }
            DrawFrame(time, notice.destination.rectTransform);
            yield return null;
        }
    }

    /// <summary>애니메이션의 각 구간을 가속과 감속이 있는 진행률로 바꾼다.</summary>
    private static float Progress(float time, float start, float end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
    }

    /// <summary>원본 아이콘의 실제 중심과 폭을 화면 좌표계로 옮겨 해상도와 안전 영역 변화를 따라간다.</summary>
    private void DrawFrame(float time, RectTransform destination)
    {
        float shade = Progress(time, 0f, 0.65f) * (1f - Progress(time, FlightTime, ArrivalTime));
        float art = Progress(time, 0.28f, 1.12f) * (1f - Progress(time, 4.3f, 5.1f));
        float text = Progress(time, 1.1f, 1.48f) * (1f - Progress(time, 4.16f, 4.72f));
        _shade.color = new Color(0.02f, 0.015f, 0.08f, shade * 0.9f);
        _background.color = new Color(1f, 1f, 1f, art * 0.67f);
        _milestone.alpha = text;
        _title.alpha = text;
        _title.rectTransform.localScale = Vector3.one * (0.88f + 0.12f * text);
        _description.alpha = text * Progress(time, 1.42f, 1.9f);

        Vector2 origin = _effects.rectTransform.anchoredPosition;
        Vector2 target = transform.InverseTransformPoint(destination.TransformPoint(destination.rect.center));
        float width = transform.InverseTransformVector(destination.TransformVector(Vector3.right * destination.rect.width)).magnitude;
        float flight = Progress(time, FlightTime, ArrivalTime);
        float reveal = Progress(time, 0.76f, RevealTime + 0.08f);
        float pulse = Progress(time, 0.75f, RevealTime) * (1f - Progress(time, RevealTime, 1.62f));
        float scale = Mathf.Lerp(0.24f, 1f, reveal) + 0.16f * pulse + 0.022f * Mathf.Sin(time * 3f);
        scale = Mathf.Lerp(scale, width / _icon.rectTransform.rect.width, flight);
        _icon.rectTransform.localScale = Vector3.one * scale;
        _icon.color = new Color(1f, 1f, 1f, reveal);
        _icon.rectTransform.anchoredPosition = origin + ContentUnlockEffects.GetFlightOffset(target - origin, flight);
        _effects.SetFrame(time, art, pulse, flight, target - origin, Progress(time, ArrivalTime, Duration));
    }
}

using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>전투 시간을 멈춘 상태에서 용사의 시전과 정령의 궤도, 영혼의 각인 출현을 연출한다.</summary>
public sealed class RebirthCast : MonoBehaviour
{
    [SerializeField] private Image _hero; // 시전 동작을 순서대로 표시한다.
    [SerializeField] private Sprite[] _frames; // 검을 들어 올리는 용사의 시전 프레임이다.
    [SerializeField] private RectTransform _spirit; // 용사를 감싸며 중앙으로 모이는 정령이다.
    [SerializeField] private RectTransform _halo; // 용사 뒤의 회전하는 별 무리다.
    [SerializeField] private Image _soul; // 검을 들어 올린 뒤 나타나는 각인이다.
    [SerializeField] private Image _flash; // 마지막에 장면을 덮는 빛이다.
    [SerializeField, Min(0.1f)] private float _duration = 2.4f; // 시전 전체 길이(초)다.

    /// <summary>전투가 멈춰 있어도 용사의 상승, 정령의 회전, 각인 출현과 마지막 섬광을 순서대로 재생한다.</summary>
    internal IEnumerator PlayRoutine()
    {
        gameObject.SetActive(true);
        AudioManager.Instance.PlaySoundEffect(SoundEffectId.SkillCast);

        for (float elapsed = 0; elapsed < _duration; elapsed += Time.unscaledDeltaTime)
        {
            float progress = elapsed / _duration;
            float rise = Mathf.SmoothStep(0, 1, progress * 1.7f);
            float reveal = Mathf.SmoothStep(0, 1, (progress - 0.54f) * 4);

            // 상승이 끝나면 마지막 시전 자세를 유지한 채 각인과 교차하며 사라진다.
            int frameIndex = Mathf.Min(_frames.Length - 1, (int)(rise * _frames.Length));
            _hero.sprite = _frames[frameIndex];
            _hero.rectTransform.anchoredPosition = Vector2.up * Mathf.Lerp(-124f, 130f, rise);
            _hero.color = new Color(1, 1, 1, 1 - reveal);

            // 정령이 타원을 그리며 돌다가 각인이 나타날수록 중심으로 모인다.
            float angle = progress * Mathf.PI * 4;
            Vector2 orbit = new Vector2(Mathf.Cos(angle) * 290f, Mathf.Sin(angle) * 156f);
            _spirit.anchoredPosition = orbit * (1 - reveal);
            _halo.localRotation = Quaternion.Euler(0, 0, -220 * progress);
            _halo.localScale = Vector3.one * (0.45f + rise * 0.55f + reveal * 0.18f);

            _soul.color = new Color(1, 1, 1, reveal);
            _soul.rectTransform.localScale = Vector3.one * (0.4f + 0.6f * reveal);

            // 마지막 16% 구간에 화면을 빛으로 덮어 씬 전환을 가린다.
            float flashAlpha = Mathf.SmoothStep(0, 1, (progress - 0.84f) / 0.16f);
            _flash.color = new Color(0.83f, 0.97f, 1f, flashAlpha);
            yield return null;
        }
    }

    /// <summary>이번 회차를 유지해야 할 때 시전 화면과 입력 차단을 해제한다.</summary>
    internal void Hide()
    {
        gameObject.SetActive(false);
    }
}

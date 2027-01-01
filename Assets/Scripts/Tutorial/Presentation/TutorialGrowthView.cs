using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>실전과 같은 패널에서 연습용 무기와 정령의 전후 차이만 보여 준다.</summary>
[Serializable]
internal sealed class TutorialGrowthView
{
    [SerializeField] private TMP_Text _forgeLevel; // 재련 성공 단계
    [SerializeField] private TMP_Text _forgePower; // 무기의 일반 공격 배율
    [SerializeField] private TMP_Text _forgeAction; // 연습 완료 안내
    [SerializeField] private Image _ring; // 누적 정수 비율
    [SerializeField] private TMP_Text _progress; // 정수 누적량
    [SerializeField] private TMP_Text _essence; // 훈련에서 쓸 수 있는 정수
    [SerializeField] private TMP_Text _grade; // 정령 각성 단계
    [SerializeField] private TMP_Text _feedHint; // 첫 각성 효과 안내
    [SerializeField] private Image _portrait; // 각성 패널의 초상화
    [SerializeField] private Image _spirit; // 용사 옆에 떠 있는 정령
    [SerializeField] private Sprite _awakened; // 실전의 첫 각성 외형

    /// <summary>훈련에서는 첫 재련 성공 사례를 확정해서 보여 준다.</summary>
    internal void ShowRefinement()
    {
        _forgeLevel.text = "<color=#80E5BD>+1 성공</color>";
        _forgePower.text = "x1.00 → <color=#80E5BD>x1.10</color>";
        _forgeAction.text = "연습 완료";
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RefinementSuccess);
    }

    /// <summary>마지막 정수를 채우고 훈련장과 성소의 정령을 동시에 첫 단계로 바꾼다.</summary>
    internal IEnumerator FeedRoutine()
    {
        _essence.text = "0";
        _progress.text = "10 / 10";
        for (float t = 0f; t < 0.36f; t += Time.unscaledDeltaTime)
        {
            _ring.fillAmount = Mathf.Lerp(0.9f, 1f, t / 0.36f);
            yield return null;
        }
        _ring.fillAmount = 1f;
        _grade.text = "각성 1단계";
        _feedHint.text = "정령 일반 공격력 +5%";
        _portrait.sprite = _spirit.sprite = _awakened;
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.RewardClaim);
        for (float t = 0f; t < 0.32f; t += Time.unscaledDeltaTime)
        {
            _portrait.rectTransform.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(t * Mathf.PI / 0.32f));
            yield return null;
        }
        _portrait.rectTransform.localScale = Vector3.one;
    }
}

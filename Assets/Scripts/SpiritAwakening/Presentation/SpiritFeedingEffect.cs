using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>성소의 정령을 가볍게 띄우고 정수 흡수와 진화 동작을 재생한다.</summary>
public sealed class SpiritFeedingEffect : MonoBehaviour
{
    [SerializeField] private Image _particle; // 보유량 아이콘에서 출발하는 재사용 정수 이미지다.
    [SerializeField] private RectTransform _origin; // 흡수 연출이 출발하는 성소의 정수 보유량 아이콘이다.
    [SerializeField] private RectTransform _portrait; // 정수 도착점과 부유·확대 동작을 공유하는 정령의 중심이다.
    [SerializeField] private AudioClip _feedSound; // 정수 한 개를 소비할 때 재생하는 흡수음이다.
    private Sequence _sequence; // 연속 먹이와 패널 닫기 때 정리할 현재 연출이다.

    private Tween _hover; // 먹이 소모 여부와 무관하게 패널이 열린 동안만 반복하는 부유 동작이다.
    private float _restY; // 패널을 닫을 때 되돌릴 중심의 높이다.

    /// <summary>정령의 터치 영역은 고정하고 그 안의 모습만 가볍게 위아래로 움직인다.</summary>
    private void OnEnable()
    {
        _restY = _portrait.anchoredPosition.y;
        _hover = _portrait.DOAnchorPosY(_restY + 7f, 1.1f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
    }

    /// <summary>정수를 보유량 아이콘에서 정령까지 띄운다. 진화 시 도착 순간에 외형을 바꾸고 크게 강조한다.</summary>
    public void PlayAbsorption(Sprite icon, float interval, TweenCallback onEvolution = null)
    {
        StopEffect();
        AudioManager.Instance?.PlaySoundEffect(_feedSound);
        bool evolved = onEvolution != null;
        float travel = Mathf.Min(0.25f, interval * 0.625f);
        _particle.sprite = icon;
        _particle.gameObject.SetActive(true);
        _particle.rectTransform.position = _origin.position;
        _particle.rectTransform.localScale = Vector3.one;
        _sequence = DOTween.Sequence();
        _sequence.Append(_particle.rectTransform.DOMoveX(_portrait.position.x, travel).SetEase(Ease.InQuad));
        _sequence.Join(_particle.rectTransform.DOMoveY(_portrait.position.y, travel).SetEase(Ease.OutQuad));
        _sequence.Join(_particle.rectTransform.DOScale(0.35f, travel).SetEase(Ease.InQuad));
        _sequence.AppendCallback(() => _particle.gameObject.SetActive(false));
        if (evolved)
        {
            _sequence.AppendCallback(onEvolution);
        }
        _sequence.Append(_portrait.DOScale(evolved ? 1.16f : 1.05f, evolved ? 0.17f : 0.06f));
        _sequence.Append(_portrait.DOScale(1f, evolved ? 0.28f : 0.09f).SetEase(Ease.OutSine));
        _sequence.OnKill(() => _sequence = null);
    }

    /// <summary>탭을 닫을 때 부유와 흡수 동작을 정리하고 정령을 원래 높이로 되돌린다.</summary>
    private void OnDisable()
    {
        _hover?.Kill();
        _hover = null;
        _portrait.anchoredPosition = new Vector2(_portrait.anchoredPosition.x, _restY);
        StopEffect();
    }

    /// <summary>재사용 전에 이동과 확대를 중단하고 원래 표시 상태로 돌아간다.</summary>
    private void StopEffect()
    {
        _sequence?.Kill();
        _particle.gameObject.SetActive(false);
        _portrait.localScale = Vector3.one;
    }
}

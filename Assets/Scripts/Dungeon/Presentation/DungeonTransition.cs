using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>전투가 멈춘 동안 던전과 스테이지 사이의 화면 교체를 가리고 입력을 차단한다.</summary>
public sealed class DungeonTransition : MonoBehaviour
{
    [SerializeField] private CanvasGroup _curtain; // 전투와 팝업 위를 덮는 불투명 배경이다.
    [SerializeField] private RectTransform _emblem; // 중앙의 아이콘과 금색 장식, 목적지 이름을 묶는다.
    [SerializeField] private Image _icon; // 목적지에 따라 광산 또는 귀환 아이콘을 표시한다.
    [SerializeField] private TMP_Text _title; // 진입할 던전 이름이나 복귀 안내다.
    [SerializeField] private Sprite _returnIcon; // 원래 전투로 돌아갈 때 표시할 성문이다.

    private Sequence _sequence; // 중복 전환을 막고 화면 비활성화 시 연출을 해제한다.

    public bool IsPlaying => _sequence != null;

    /// <summary>1.5초 전환 중 암전에서 대상을 교체하고 가림막이 유지될 때 미사용 리소스를 회수한다.</summary>
    public void Play(string title, Sprite icon, TweenCallback onCovered, TweenCallback onFinished)
    {
        if (IsPlaying)
        {
            return;
        }

        _icon.sprite = icon != null ? icon : _returnIcon;
        _title.text = title;
        _curtain.alpha = 0f;
        _emblem.localScale = Vector3.one * 0.86f;
        _curtain.gameObject.SetActive(true);

        const float fadeOut = 0.4f;
        const float hold = 0.6f;
        const float fadeIn = 0.5f;

        _sequence = DOTween.Sequence().SetUpdate(true);
        _sequence.Append(_curtain.DOFade(1f, fadeOut).SetEase(Ease.InOutSine));
        _sequence.Join(_emblem.DOScale(1f, fadeOut).SetEase(Ease.OutCubic));
        _sequence.AppendCallback(onCovered);
        _sequence.AppendInterval(hold);
        _sequence.InsertCallback(fadeOut + 0.1f, GameManager.Instance.ReleaseCoveredAssets);
        _sequence.Append(_curtain.DOFade(0f, fadeIn).SetEase(Ease.InOutSine));
        _sequence.Join(_emblem.DOScale(1.06f, fadeIn).SetEase(Ease.InSine));
        _sequence.OnKill(() =>
        {
            _sequence = null;
            _curtain.gameObject.SetActive(false);
            onFinished();
        });
    }

    /// <summary>열려 있는 전환을 중단할 때도 입력 차단과 호출자의 일시정지를 해제한다.</summary>
    private void OnDisable()
    {
        _sequence?.Kill();
    }
}

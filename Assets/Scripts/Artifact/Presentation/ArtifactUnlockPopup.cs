using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>전투 배경 위에 조건, 유물, 대사와 효과를 순서대로 보여 준다.</summary>
public sealed class ArtifactUnlockPopup : Popup, IPointerDownHandler, IPointerClickHandler
{
    private const float DismissDelay = 0.6f; // 공격 연타가 발견 직후의 화면을 넘기지 못하게 하는 시간이다.
    [SerializeField] private Image _icon; // 해금된 유물의 원본 스프라이트다.
    [SerializeField] private TextMeshProUGUI _name; // 해금한 유물 이름이다.
    [SerializeField] private TextMeshProUGUI _condition; // 달성한 획득 조건이다.
    [SerializeField] private TextMeshProUGUI _description; // 설정의 한 줄 대사다.
    [SerializeField] private TextMeshProUGUI _effect; // 실제 적용된 영구 효과다.
    [SerializeField] private ParticleSystem _unlockParticle; // 아이콘 주변에 퍼지는 입자다.
    [SerializeField] private ArtifactHalo _halo; // 아이콘 뒤에서 펼쳐지는 등급별 광륜이다.
    [SerializeField] private Image _background; // 가장자리까지 은은한 등급색을 입히는 전체 화면 입력 영역이다.
    [SerializeField] private TextMeshProUGUI _rarity; // 유물 이름 위에 표시할 등급이다.
    [SerializeField] private TextMeshProUGUI _tapLabel; // 안내 문구 양옆에 같은 등급색의 장식을 표시한다.
    [SerializeField] private CanvasGroup _tapHint; // 글자 메시를 다시 만들지 않고 안내 문구의 밝기를 조절한다.
    [SerializeField] private CanvasGroup _reveal; // 화면 전체의 등장 투명도다.
    private Sequence _sequence; // 연속 발견 시 앞선 등장 연출을 중단한다.
    private Tween _hintPulse; // 입력을 받을 수 있을 때만 반복하는 안내 점멸이다.
    private int? _pressedPointer; // 이번 연출의 입력 대기 시간이 지난 뒤 누른 포인터다.

    public GameObject Overlay => overlay;

    /// <summary>입력을 즉시 덮고 게임 시간과 무관하게 등장 연출을 재생한다.</summary>
    public override void Open()
    {
        StopPresentation();
        _tapHint.alpha = 0f;
        overlay.SetActive(true);
        _reveal.alpha = 0f;
        _halo.rectTransform.localScale = Vector3.one * 0.55f;
        _icon.rectTransform.localScale = Vector3.zero;
        _rarity.rectTransform.localScale = Vector3.zero;
        _name.rectTransform.localScale = Vector3.zero;
        _description.rectTransform.localScale = Vector3.zero;
        _effect.rectTransform.localScale = Vector3.zero;
        _sequence = DOTween.Sequence().SetUpdate(true);
        _sequence.Append(_reveal.DOFade(1f, 0.18f));
        _sequence.Join(_halo.rectTransform.DOScale(1f, 0.48f).SetEase(Ease.OutCubic));
        _sequence.Insert(0.08f, _icon.rectTransform.DOScale(1f, 0.34f).SetEase(Ease.OutBack));
        _sequence.Insert(0.18f, _rarity.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutCubic));
        _sequence.Insert(0.22f, _name.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutCubic));
        _sequence.Insert(0.28f, _description.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutCubic));
        _sequence.Insert(0.36f, _effect.rectTransform.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
        _sequence.InsertCallback(DismissDelay, ShowTapHint);
        _unlockParticle.Play();
    }

    /// <summary>등장 연출이 끝날 때 게임 시간과 무관하게 안내 문구를 점멸한다.</summary>
    private void ShowTapHint()
    {
        _tapHint.alpha = 1f;
        _hintPulse = _tapHint.DOFade(0.54f, 0.85f).SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
    }

    /// <summary>안내가 나타나기 전에 누른 손가락은 늦게 떼도 닫기 입력으로 인정하지 않는다.</summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (_hintPulse != null && eventData.button == PointerEventData.InputButton.Left)
        {
            _pressedPointer = eventData.pointerId;
        }
    }

    /// <summary>이번에 열린 유물 화면에서 시작하고 끝난 탭 하나로 한 건만 닫는다.</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (_pressedPointer == eventData.pointerId && eventData.button == PointerEventData.InputButton.Left)
        {
            Close();
        }
    }

    /// <summary>화면을 닫고 대기 중인 다음 발견을 허용한다.</summary>
    public override void Close()
    {
        StopPresentation();
        base.Close();
    }

    /// <summary>씬을 떠날 때도 점멸과 입자가 남지 않게 한다.</summary>
    private void OnDisable()
    {
        StopPresentation();
    }

    /// <summary>다음 유물로 입력과 연출이 이어지지 않도록 초기화한다.</summary>
    private void StopPresentation()
    {
        _pressedPointer = null;
        _sequence?.Kill();
        _sequence = null;
        _hintPulse?.Kill();
        _hintPulse = null;
        _unlockParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    /// <summary>도감과 동일한 등급과 색상, 아이콘과 이름, 대사, 달성 조건 및 효과를 표시한다.</summary>
    public void SetArtifactUnlockPopup(ArtifactConfig artifactConfig)
    {
        var style = ArtifactText.GetRarityStyle(artifactConfig.rarity);
        _halo.SetHaloColors(style.Accent, style.Glow);
        _background.color = style.Background;
        _rarity.text = style.Label;
        _rarity.color = style.Accent;
        string accent = ColorUtility.ToHtmlStringRGB(style.Accent);
        string diamond = $"<color=#{accent}><size=75%>◆</size></color>";
        _tapLabel.text = $"{diamond}  화면을 터치하세요  {diamond}";
        _icon.sprite = artifactConfig.icon;
        _name.text = artifactConfig.artifactName;
        _description.text = artifactConfig.description;
        _condition.text = ArtifactText.CreateConditionText(artifactConfig);
        _effect.text = ArtifactText.CreateEffectText(artifactConfig, highlight: false);
    }
}

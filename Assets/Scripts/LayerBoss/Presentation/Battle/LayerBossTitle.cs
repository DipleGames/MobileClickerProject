using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>등장과 보스전 결과에 같은 명패를 사용하고 다음 도전 전에 씬의 설정을 복원한다.</summary>
public sealed class LayerBossTitle
{
    private readonly CanvasGroup _title; // 명패 전체의 투명도
    private readonly RectTransform _plate; // 명패 위치와 크기
    private readonly TMP_Text _epithet; // 등장 칭호 또는 결과에 따른 이동 안내
    private readonly TMP_Text _nameplate; // 보스 이름 또는 전투 결과 문구
    private readonly Image[] _introDividers; // 결과 문양을 표시할 때 숨기는 등장 명패의 장식선
    private readonly Vector2 _epithetOrigin; // 등장 칭호 위치
    private readonly Vector2 _nameOrigin; // 등장 이름 위치
    private readonly float _epithetSize; // 등장 칭호 크기
    private readonly Color _nameColor; // 등장 이름의 글자색
    private readonly VertexGradient _nameGradient; // 등장 이름의 그라데이션 설정
    private readonly bool _useNameGradient; // 등장 이름에 그라데이션을 사용하는지 여부
    private LayerVictoryCrest _crest; // 격파와 시간 초과에 맞춰 색과 모양을 바꾸는 문양
    private Image _hourglass; // 시간 초과 때만 표시할 타이머 아이콘 사본
    private readonly Vector2 _origin; // 등장 명패 위치
    private readonly string _originalName; // 자간이 포함된 보스 이름
    private readonly string _originalEpithet; // 등장 칭호
    private readonly Color _originalColor; // 씬의 칭호 기본색
    private readonly float _originalSize; // 보스 이름의 글자 크기
    private bool _isNereia; // 진주에서 용사가 나온 뒤에 명패를 표시한다.
    private float _resultScale; // 화면 크기에 맞춘 결과 명패 배율
    private float _resultHeight; // 결과별 전투 영역 위쪽의 표시 위치
    private bool _isTimeout; // 시간 초과 시 명패를 위에서 내려놓는다.

    /// <summary>도전이 끝나면 복원할 명패의 문구와 색, 배치를 기억한다.</summary>
    public LayerBossTitle(CanvasGroup title, TMP_Text epithet, TMP_Text nameplate)
    {
        _title = title;
        _plate = (RectTransform)title.transform;
        _epithet = epithet;
        _nameplate = nameplate;
        _introDividers = System.Array.FindAll(title.GetComponentsInChildren<Image>(true), image => image.enabled);
        _epithetOrigin = epithet.rectTransform.anchoredPosition;
        _nameOrigin = nameplate.rectTransform.anchoredPosition;
        _epithetSize = epithet.fontSize;
        _nameColor = nameplate.color;
        _nameGradient = nameplate.colorGradient;
        _useNameGradient = nameplate.enableVertexGradient;
        _origin = _plate.anchoredPosition;
        _originalName = nameplate.text;
        _originalEpithet = epithet.text;
        _originalSize = nameplate.fontSize;
        _originalColor = epithet.color;
    }

    /// <summary>세로 영상의 하단 여백에 등급을 포함한 이름과 보스별 칭호를 배치한다.</summary>
    public void SetBoss(LayerBossChallenge challenge)
    {
        Rect canvas = ((RectTransform)_plate.parent).rect;
        float scale = Mathf.Min(canvas.width / 1080f, canvas.height / 1920f);
        _plate.localScale = Vector3.one * scale;
        _plate.anchoredPosition = Vector2.down * (700f * scale);
        _isNereia = challenge.Boss.style == LayerBossStyle.Nereia;
        _epithet.color = Color.Lerp(Color.white, challenge.Boss.accent, 0.62f) * challenge.RankColor;
        _epithet.text = challenge.Boss.epithet;
        _nameplate.text = challenge.Name == challenge.Boss.name
            ? $"<cspace=0.34em>{challenge.Name}</cspace>"
            : challenge.Name;
        _nameplate.fontSize = Mathf.Min(_originalSize, 890f / challenge.Name.Length);
    }

    /// <summary>등장 컷신의 전주에 맞춰 보스 이름을 띄웠다가 숨긴다.</summary>
    public void UpdateIntro(float elapsed)
    {
        float start = _isNereia ? 4.18f : 3.82f;
        float end = _isNereia ? 5.97f : 5.8f;
        float reveal = Mathf.SmoothStep(0f, 1f, (elapsed - start) / 0.52f);
        float fade = Mathf.SmoothStep(1f, 0f, (elapsed - end) / 0.51f);
        _title.alpha = reveal * fade;
    }

    /// <summary>금빛 문양 중앙에 등급을 포함한 격파 문구를 놓고 구분선 아래에 다음 계층을 배치한다.</summary>
    public void ShowVictory(string bossName, int layer)
    {
        SetResult($"{bossName} 격파", $"제{layer}계층 시작", false);
    }

    /// <summary>붉은 복귀 명패 위에 보스전 시간 표시와 같은 모래시계를 한 번만 복제해 사용한다.</summary>
    public void ShowTimeout(string destination)
    {
        SetResult("시간 초과", destination, true);
        if (_hourglass == null)
        {
            Image icon = HUDManager.Instance.GetBossTimerIcon();
            if (icon == null)
            {
                return;
            }
            _hourglass = Object.Instantiate(icon, _plate, false);
            _hourglass.raycastTarget = false;
            _hourglass.preserveAspect = true;
            RectTransform rect = _hourglass.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = Vector2.up * 119f;
            rect.sizeDelta = new Vector2(69f, 103f);
        }
        _hourglass.gameObject.SetActive(true);
    }

    /// <summary>전투 결과에 맞춰 장식과 문구의 색, 화면상의 높이를 정한다.</summary>
    private void SetResult(string headline, string detail, bool isTimeout)
    {
        _isTimeout = isTimeout;
        if (_crest == null)
        {
            _crest = _plate.gameObject.AddComponent<LayerVictoryCrest>();
            _crest.raycastTarget = false;
        }
        _crest.SetTimeoutStyle(isTimeout);
        _crest.enabled = true;
        foreach (Image divider in _introDividers)
        {
            divider.enabled = false;
        }

        _nameplate.text = $"<cspace=0.05em>{headline}</cspace>";
        _nameplate.fontSize = Mathf.Min(101f, 890f / headline.Length);
        _nameplate.rectTransform.anchoredPosition = Vector2.down * 5f;
        Color top = new Color32(255, 249, 238, 255);
        Color bottom = isTimeout ? new Color32(255, 120, 87, 255) : new Color32(255, 205, 103, 255);
        _nameplate.color = Color.white;
        _nameplate.colorGradient = new VertexGradient(top, top, bottom, bottom);
        _nameplate.enableVertexGradient = true;

        _epithet.text = detail;
        _epithet.fontSize = 46f;
        _epithet.color = isTimeout ? new Color32(255, 219, 203, 255) : new Color32(255, 243, 189, 255);
        _epithet.rectTransform.anchoredPosition = Vector2.down * 159f;

        Rect canvas = ((RectTransform)_plate.parent).rect;
        _resultScale = Mathf.Min(canvas.width / 1080f, canvas.height / 1920f);
        _resultHeight = canvas.height * (isTimeout ? 0.209f : 0.136f);
    }

    /// <summary>결과 문구가 자리 잡으면 다음 계층 또는 복귀 위치를 밝히고 두 문구를 함께 지운다.</summary>
    public void UpdateResult(float reveal, float detail, float fade)
    {
        _title.alpha = reveal * (1f - fade);
        _epithet.alpha = detail;
        float offset = (_isTimeout ? 36f : -48f) * (1f - reveal) + 24f * fade;
        _plate.anchoredPosition = Vector2.up * (_resultHeight + offset * _resultScale);
        _plate.localScale = Vector3.one * _resultScale * Mathf.Lerp(_isTimeout ? 1.06f : 0.94f, 1f, reveal);
    }

    /// <summary>결과 문양과 모래시계를 숨기고 등장 명패의 장식선, 글자 스타일과 배치를 복원한다.</summary>
    public void ResetTitle()
    {
        if (_hourglass != null)
        {
            _hourglass.gameObject.SetActive(false);
        }
        if (_crest != null && _crest.enabled)
        {
            _crest.enabled = false;
            foreach (Image divider in _introDividers)
            {
                divider.enabled = true;
            }
            _epithet.rectTransform.anchoredPosition = _epithetOrigin;
            _epithet.fontSize = _epithetSize;
            _nameplate.rectTransform.anchoredPosition = _nameOrigin;
            _nameplate.color = _nameColor;
            _nameplate.colorGradient = _nameGradient;
            _nameplate.enableVertexGradient = _useNameGradient;
        }
        _epithet.text = _originalEpithet;
        _epithet.color = _originalColor;
        _nameplate.text = _originalName;
        _nameplate.fontSize = _originalSize;
        _plate.anchoredPosition = _origin;
        _plate.localScale = Vector3.one;
        _title.alpha = 0f;
    }
}

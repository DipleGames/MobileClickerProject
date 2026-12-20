using TMPro;
using UnityEngine;

/// <summary>등장과 격파에 같은 명패를 사용하고 다음 도전 전에 씬의 설정을 복원한다.</summary>
public sealed class LayerBossTitle
{
    private readonly CanvasGroup _title; // 명패 전체의 투명도
    private readonly RectTransform _plate; // 명패 위치와 크기
    private readonly TMP_Text _epithet; // 칭호 또는 격파 안내
    private readonly TMP_Text _nameplate; // 보스 이름 또는 다음 계층
    private readonly Vector2 _origin; // 등장 명패 위치
    private readonly string _originalName; // 자간이 포함된 보스 이름
    private readonly string _originalEpithet; // 등장 칭호
    private readonly Color _originalColor; // 씬의 칭호 기본색
    private readonly float _originalSize; // 보스 이름의 글자 크기
    private float _victoryScale; // 화면 크기에 맞춘 격파 명패 배율
    private float _victoryHeight; // 전투 영역 위쪽의 표시 위치

    /// <summary>도전이 끝나면 복원할 명패의 문구와 색, 배치를 기억한다.</summary>
    public LayerBossTitle(CanvasGroup title, TMP_Text epithet, TMP_Text nameplate)
    {
        _title = title;
        _plate = (RectTransform)title.transform;
        _epithet = epithet;
        _nameplate = nameplate;
        _origin = _plate.anchoredPosition;
        _originalName = nameplate.text;
        _originalEpithet = epithet.text;
        _originalSize = nameplate.fontSize;
        _originalColor = epithet.color;
    }

    /// <summary>등급 색을 적용하고 기본 세레네의 자간을 보존하며 긴 이름은 명패 폭에 맞춘다.</summary>
    public void SetBoss(LayerBossChallenge challenge)
    {
        _epithet.color = _originalColor * challenge.RankColor;
        if (challenge.Boss.style != LayerBossStyle.Selene || challenge.Name != challenge.Boss.name)
        {
            _epithet.text = challenge.Boss.epithet;
            _nameplate.text = challenge.Name;
            _nameplate.fontSize = Mathf.Min(_originalSize, 890f / challenge.Name.Length);
        }
    }

    /// <summary>등장 컷신의 전주에 맞춰 보스 이름을 띄웠다가 숨긴다.</summary>
    public void UpdateIntro(float elapsed)
    {
        float reveal = Mathf.SmoothStep(0f, 1f, (elapsed - 3.12f) / 0.68f);
        float fade = Mathf.SmoothStep(1f, 0f, (elapsed - 5.5f) / 0.82f);
        _title.alpha = reveal * fade;
    }

    /// <summary>격파 문구와 다음 계층 번호를 넣고 현재 화면에 맞춰 배치를 정한다.</summary>
    public void ShowVictory(string bossName, int layer)
    {
        _epithet.text = $"{bossName} 격파";
        _nameplate.text = $"제{layer}계층 시작";
        _nameplate.fontSize = Mathf.Min(86f, 890f / _nameplate.text.Length);

        Rect canvas = ((RectTransform)_plate.parent).rect;
        _victoryScale = Mathf.Min(1f, canvas.width / 1000f, canvas.height / 1760f);
        _victoryHeight = canvas.height * 0.25f;
    }

    /// <summary>암전이 걷히는 동안 격파 명패를 위로 띄웠다가 서서히 지운다.</summary>
    public void UpdateVictory(float reveal, float fade)
    {
        _title.alpha = reveal * (1f - fade);
        _plate.anchoredPosition = Vector2.up * (_victoryHeight - 42f * (1f - reveal) + 24f * fade);
        _plate.localScale = Vector3.one * _victoryScale * (0.9f + 0.1f * reveal);
    }

    /// <summary>격파 안내를 숨기고 문구와 배치, 등급에 따라 바뀐 칭호 색을 복원한다.</summary>
    public void ResetTitle()
    {
        _epithet.text = _originalEpithet;
        _epithet.color = _originalColor;
        _nameplate.text = _originalName;
        _nameplate.fontSize = _originalSize;
        _plate.anchoredPosition = _origin;
        _plate.localScale = Vector3.one;
        _title.alpha = 0f;
    }
}

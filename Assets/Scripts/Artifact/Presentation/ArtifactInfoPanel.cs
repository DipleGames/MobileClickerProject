using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArtifactInfoPanel : MonoBehaviour
{
    [SerializeField] private Image _icon; // 선택한 유물의 아이콘이다.
    [SerializeField] private TextMeshProUGUI _name; // 보유 유물은 등급과 이름을 함께 표시한다.
    [SerializeField] private TextMeshProUGUI _description; // 유물 설정에 작성된 설명이다.
    [SerializeField] private TextMeshProUGUI _effect; // 유물의 보유 효과와 수치다.
    [SerializeField] private TextMeshProUGUI _condition; // 이미 발견한 유물의 조건만 표시한다.
    [SerializeField] private Sprite _emptyIcon; // 처음 발견하기 전까지 공통 자물쇠를 표시한다.

    /// <summary>잠긴 유물은 자물쇠와 효과만 보여주고, 보유 유물에 한해 등급과 이름, 대사와 달성 조건을 공개한다.</summary>
    public void ShowArtifact(ArtifactRuntime artifact)
    {
        ArtifactConfig config = artifact.Config;
        bool owned = artifact.IsUnlocked;
        _icon.sprite = owned ? config.icon : _emptyIcon;
        _icon.enabled = _icon.sprite != null;
        float scale = owned ? 1f : 0.72f;
        _icon.rectTransform.DOKill();
        _icon.rectTransform.localScale = Vector3.one * scale;
        if (Application.isPlaying && isActiveAndEnabled)
        {
            _icon.rectTransform.DOScale(scale, 0.2f).From(scale * 0.82f).SetEase(Ease.OutBack).SetUpdate(true);
        }
        if (owned)
        {
            var style = ArtifactText.GetRarityStyle(config.rarity);
            string color = ColorUtility.ToHtmlStringRGB(style.Accent);
            _name.text = $"<size=75%><color=#{color}>{style.Label}</color></size>  {config.artifactName}";
        }
        else
        {
            _name.text = "미발견 유물";
        }
        _description.text = owned ? config.description : string.Empty;
        _condition.text = owned ? $"<color=#E9BD70>획득 조건</color>   {ArtifactText.CreateConditionText(config)}" : string.Empty;
        string effect = ArtifactText.CreateEffectText(config, highlight: true);
        _effect.text = owned ? effect : $"<color=#CDBFDB>획득 시</color>   {effect}";
        _name.rectTransform.anchoredPosition = Vector2.down * (owned ? 0f : 42f);
        _effect.rectTransform.anchoredPosition = Vector2.up * (owned ? 0f : 28f);
    }

    /// <summary>메뉴가 닫히면 아이콘 강조를 끝낸다.</summary>
    private void OnDisable()
    {
        _icon.rectTransform.DOKill(true);
    }

    /// <summary>필터에 맞는 유물이 없을 때 이전 선택의 정보를 모두 지운다.</summary>
    public void ShowEmptyCollection(string message)
    {
        _icon.rectTransform.DOKill();
        _icon.sprite = _emptyIcon;
        _icon.enabled = _emptyIcon != null;
        _icon.rectTransform.localScale = Vector3.one * 0.72f;
        _name.rectTransform.anchoredPosition = Vector2.down * 42f;
        _name.text = message;
        _description.text = string.Empty;
        _effect.text = string.Empty;
        _condition.text = string.Empty;
    }
}

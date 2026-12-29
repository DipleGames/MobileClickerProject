using TMPro;
using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class ArtifactSlot : MonoBehaviour
{
    [Header("디버그용")]
    [SerializeField] private ArtifactConfig _artifactConfig; // 해금한 유물에 한해 현재 표시 중인 설정을 확인한다.

    [Header("UI")]
    [SerializeField] private Button _button; // 미발견 유물도 효과를 조회할 수 있는 선택 버튼이다.
    [SerializeField] private TMP_Text _number; // 필터와 페이지에 관계없이 유지하는 도감 순번이다.
    [SerializeField] private Image _icon; // 해금 후에만 실제 스프라이트를 받는다.
    [FormerlySerializedAs("lockOverlay")]
    [SerializeField] private GameObject _lockOverlay; // 잠겨 있는 동안 공통 자물쇠만 표시한다.
    [SerializeField] private Sprite _lockedFrame; // 미발견 유물의 공통 테두리다.
    [SerializeField] private Sprite _collectedFrame; // 보유한 유물의 기본 테두리다.
    [SerializeField] private Sprite _selectedFrame; // 상단에 표시 중인 유물의 강조 테두리다.

    private ArtifactRuntime _artifactRuntime; // 현재 슬롯에 연결된 유물의 해금 상태다.
    private Action<ArtifactSlot> _select; // 도감에서 유물을 선택할 때 호출한다.
    public ArtifactRuntime ArtifactRuntime => _artifactRuntime;
    public int CatalogNumber { get; private set; } // 정렬과 무관하게 고정되는 도감 순번이다.

    /// <summary>목록이 열려 있는 동안에만 선택 입력을 연결한다.</summary>
    private void OnEnable()
    {
        _button.onClick.AddListener(HandleArtifactSlotClicked);
    }

    /// <summary>목록이 닫히면 선택 입력을 해제한다.</summary>
    private void OnDisable()
    {
        _button.onClick.RemoveListener(HandleArtifactSlotClicked);
    }

    /// <summary>도감 초기화 시 슬롯에 유물과 원본 순번을 연결하고 잠긴 정보는 비운다.</summary>
    public void SetArtifactSlot(ArtifactRuntime artifactRuntime, Action<ArtifactSlot> select, int number)
    {
        _artifactRuntime = artifactRuntime;
        _select = select;
        CatalogNumber = number;
        _number.text = $"No.{CatalogNumber:00}";
        RefreshSlot(false);
    }

    /// <summary>보유한 슬롯에 등급색을 적용하고 선택된 슬롯은 강조 테두리와 번호로 구분한다.</summary>
    public void RefreshSlot(bool selected)
    {
        bool unlocked = _artifactRuntime != null && _artifactRuntime.IsUnlocked;
        _artifactConfig = unlocked ? _artifactRuntime.Config : null;
        _icon.sprite = unlocked ? _artifactConfig.icon : null;
        _icon.gameObject.SetActive(unlocked);
        _lockOverlay.SetActive(!unlocked);
        _button.interactable = _artifactRuntime != null;
        _button.image.sprite = selected ? _selectedFrame : unlocked ? _collectedFrame : _lockedFrame;
        _button.image.color = unlocked ? GetFrameColor(_artifactConfig.rarity, selected) : Color.white;
        _number.color = selected ? new Color32(255, 213, 126, 255) : new Color32(200, 185, 216, 255);
    }

    /// <summary>기본과 선택 테두리의 금빛을 각각 보정해 등급색을 유지한다.</summary>
    private static Color GetFrameColor(ArtifactRarity rarity, bool selected)
    {
        Color accent = ArtifactText.GetRarityStyle(rarity).Accent;
        Color correction = selected ? new Color(0.72f, 0.8f, 1f) : new Color(0.58f, 0.72f, 1f);
        Color tint = accent * correction;
        float peak = tint.maxColorComponent;
        return new Color(tint.r / peak, tint.g / peak, tint.b / peak);
    }

    /// <summary>해금 여부와 관계없이 선택을 도감에 전달한다.</summary>
    private void HandleArtifactSlotClicked()
    {
        if (_artifactRuntime != null)
        {
            _select?.Invoke(this);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class ArtifactSlot : MonoBehaviour
{
    [Header("디버그용")]
    [SerializeField] private ArtifactConfig _artifactConfig; // 해금한 유물에 한해 현재 표시 중인 설정을 확인한다.

    [Header("UI")]
    [SerializeField] private Button _button; // 해금된 슬롯만 선택할 수 있는 버튼이다.
    [SerializeField] private Image _icon; // 해금 후에만 실제 스프라이트를 받는다.
    [FormerlySerializedAs("lockOverlay")]
    [SerializeField] private GameObject _lockOverlay; // 잠겨 있는 동안 공통 자물쇠만 표시한다.
    [SerializeField] private Sprite _lockedFrame; // 미발견 유물의 공통 테두리다.
    [SerializeField] private Sprite _collectedFrame; // 보유한 유물의 기본 테두리다.
    [SerializeField] private Sprite _selectedFrame; // 상단에 표시 중인 유물의 강조 테두리다.

    private ArtifactRuntime _artifactRuntime; // 현재 슬롯에 연결된 유물의 해금 상태다.
    private Action<ArtifactSlot> _select; // 도감에서 보유 유물을 선택할 때 호출한다.
    public ArtifactRuntime ArtifactRuntime => _artifactRuntime;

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

    /// <summary>도감 초기화 시 슬롯을 현재 유물에 연결하고 잠긴 정보는 비운다.</summary>
    public void SetArtifactSlot(ArtifactRuntime artifactRuntime, Action<ArtifactSlot> select)
    {
        _artifactRuntime = artifactRuntime;
        _select = select;
        RefreshSlot(false);
    }

    /// <summary>잠긴 슬롯은 자물쇠만 남기고, 해금한 슬롯은 선택 상태에 맞게 강조한다.</summary>
    public void RefreshSlot(bool selected)
    {
        bool unlocked = _artifactRuntime != null && _artifactRuntime.IsUnlocked;
        _artifactConfig = unlocked ? _artifactRuntime.Config : null;
        _icon.sprite = unlocked ? _artifactConfig.icon : null;
        _icon.gameObject.SetActive(unlocked);
        _lockOverlay.SetActive(!unlocked);
        _button.interactable = unlocked;
        _button.image.sprite = !unlocked ? _lockedFrame : selected ? _selectedFrame : _collectedFrame;
    }

    /// <summary>잠긴 유물은 현재 선택과 상세 표시를 변경하지 않는다.</summary>
    private void HandleArtifactSlotClicked()
    {
        if (_artifactRuntime != null && _artifactRuntime.IsUnlocked)
        {
            _select?.Invoke(this);
        }
    }
}

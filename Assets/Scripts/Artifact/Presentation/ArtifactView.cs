using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ArtifactView : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Transform _artifactSlotParent; // 아티팩트 슬롯의 부모 오브젝트이다.
    [SerializeField] private GameObject _artifactSlot; // 아티팩트 슬롯 프리팹.
    [SerializeField] private ArtifactUnlockPopup _artifactUnlockPopup; // 아티팩트 해금 시 나타나는 팝업 창이다.
    [SerializeField] private ArtifactInfoPanel _artifactInfoPanel; // 도감 상단에 고정된 보유 유물 상세 영역이다.
    [SerializeField] private TMP_Text _collectionCount; // 발견한 유물 개수와 전체 개수를 표시한다.
    private ArtifactSlot _selectedSlot; // 현재 강조한 보유 유물이다.
    private ArtifactManager _artifactManager; // 구독 중인 유물 매니저다.
    private readonly List<ArtifactSlot> _artifactSlots = new(); // 도감을 다시 초기화할 때 재사용할 슬롯이다.


    /// <summary>
    /// 유물 매니저의 상태 변경을 구독한다.
    /// </summary>
    private void Awake()
    {
        _artifactManager = ArtifactManager.Instance;

        if (_artifactManager != null)
        {
            _artifactManager.OnArtifactsInitialized += CreateArtifactSlots;
            _artifactManager.OnArtifactChanged += HandleArtifactChanged;
            _artifactManager.OnArtifactUnlocked += ShowArtifactUnlockPopup;
        }
    }

    /// <summary>
    /// 유물 매니저의 상태 변경 구독을 해제한다.
    /// </summary>
    private void OnDestroy()
    {
        if (_artifactManager != null)
        {
            _artifactManager.OnArtifactsInitialized -= CreateArtifactSlots;
            _artifactManager.OnArtifactChanged -= HandleArtifactChanged;
            _artifactManager.OnArtifactUnlocked -= ShowArtifactUnlockPopup;
        }
    }

    /// <summary>
    /// 연결된 유물 표시 갱신 동작을 호출한다.
    /// </summary>
    private void HandleArtifactChanged()
    {
        UpdateArtifactSlotDisplay();
    }

    /// <summary>해금이 확정된 유물에만 기존 발견 팝업과 효과음을 재생한다.</summary>
    private void ShowArtifactUnlockPopup(int artifactId)
    {
        if (!_artifactManager.Artifacts.TryGetValue(artifactId, out ArtifactRuntime artifact) || !artifact.IsUnlocked)
        {
            return;
        }

        _artifactUnlockPopup.SetArtifactUnlockPopup(artifactId);
        _artifactUnlockPopup.Overlay.SetActive(true);
        _artifactUnlockPopup.Open();
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.ArtifactUnlock);
    }

    /// <summary>보유한 슬롯의 강조와 상세 정보만 갱신한다. 목록의 스크롤 위치는 유지한다.</summary>
    private void SelectArtifact(ArtifactSlot slot)
    {
        if (slot == null || !slot.ArtifactRuntime.IsUnlocked || slot == _selectedSlot)
        {
            return;
        }

        if (_selectedSlot != null)
        {
            _selectedSlot.RefreshSlot(false);
        }
        _selectedSlot = slot;
        _selectedSlot.RefreshSlot(true);
        _artifactInfoPanel.ShowArtifact(slot.ArtifactRuntime);
    }

    /// <summary>현재 목록 순서에 맞춰 기존 슬롯을 재사용하고 이전 프로필의 선택을 비운다.</summary>
    private void CreateArtifactSlots()
    {
        _selectedSlot = null;
        int index = 0;
        foreach (ArtifactRuntime artifact in _artifactManager.Artifacts.Values)
        {
            if (index == _artifactSlots.Count)
            {
                GameObject instance = Instantiate(_artifactSlot, _artifactSlotParent);
                _artifactSlots.Add(instance.GetComponent<ArtifactSlot>());
            }
            ArtifactSlot slot = _artifactSlots[index++];
            slot.SetArtifactSlot(artifact, SelectArtifact);
            slot.gameObject.SetActive(true);
        }
        for (int i = index; i < _artifactSlots.Count; i++)
        {
            _artifactSlots[i].gameObject.SetActive(false);
        }
    }

    /// <summary>기존 선택이 없거나 다시 잠긴 경우에만 첫 보유 유물을 표시하고, 미보유 시에는 상세 내용을 모두 지운다.</summary>
    private void UpdateArtifactSlotDisplay()
    {
        ArtifactSlot firstCollected = null;
        int collected = 0;
        foreach (ArtifactSlot slot in _artifactSlots)
        {
            if (!slot.gameObject.activeSelf)
            {
                continue;
            }

            if (slot.ArtifactRuntime.IsUnlocked)
            {
                firstCollected ??= slot;
                collected++;
            }
            slot.RefreshSlot(slot == _selectedSlot);
        }

        _collectionCount.SetText("수집  {0} / {1}", collected, _artifactManager.Artifacts.Count);
        if (_selectedSlot != null && _selectedSlot.ArtifactRuntime.IsUnlocked)
        {
            return;
        }

        _selectedSlot = null;
        if (firstCollected != null)
        {
            SelectArtifact(firstCollected);
        }
        else
        {
            _artifactInfoPanel.ShowEmptyCollection();
        }
    }
}

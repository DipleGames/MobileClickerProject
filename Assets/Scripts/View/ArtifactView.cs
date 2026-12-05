using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public class ArtifactView : MonoBehaviour
{
    [SerializeField] private Transform _artifactSlotParent; // 아티팩트 슬롯의 부모 오브젝트이다.
    [SerializeField] private GameObject _artifactSlot; // 아티팩트 슬롯 프리팹.
    private ArtifactManager _artifactManager; // 구독 중인 유물 매니저다.
    private List<ArtifactSlot> _artifactSlots = new(); // 아티팩트 슬롯이 담길 리스트다.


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
        }
    }

    /// <summary>
    /// 연결된 유물 표시 갱신 동작을 호출한다.
    /// </summary>
    private void HandleArtifactChanged()
    {
        UpdateArtifactSlotDisplay();
    }

    /// <summary>
    /// 슬롯을 생성한다.
    /// </summary>
    public void CreateArtifactSlots()
    {
        foreach (var artifact in _artifactManager.Artifacts)
        {
            GameObject slotObject = Instantiate(_artifactSlot, _artifactSlotParent);
            ArtifactSlot artifactSlot = slotObject.GetComponent<ArtifactSlot>();

            artifactSlot.SetArtifact(artifact.Value);
            _artifactSlots.Add(artifactSlot);
        }
    }

    /// <summary>
    /// 아티팩트 슬롯 디스플레이를 업데이트한다 (해금 시 오버레이 제거)
    /// </summary>
    public void UpdateArtifactSlotDisplay()
    {
        foreach(var artifactSlot in _artifactSlots)
        {
            bool isUnlocked = artifactSlot.ArtifactRuntime.IsUnlocked;
            artifactSlot.lockOverlay.SetActive(!isUnlocked);
            artifactSlot.icon.SetActive(isUnlocked);
        }
    }
}

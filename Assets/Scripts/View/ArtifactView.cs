using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public class ArtifactView : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Transform _artifactSlotParent; // 아티팩트 슬롯의 부모 오브젝트이다.
    [SerializeField] private GameObject _artifactSlot; // 아티팩트 슬롯 프리팹.
    [SerializeField] private ArtifactUnlockPopup _artifactUnlockPopup; // 아티팩트 해금 시 나타나는 팝업 창이다.
    [SerializeField] private ArtifactInfoPanel _artifactInfoPanel; // 슬롯을 클릭하면 나타나는 정보 패널이다.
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

    /// <summary>
    /// 유물 해금 팝업을 표시하고 효과음을 재생한다.
    /// </summary>
    public void ShowArtifactUnlockPopup(int artifactId)
    {
        _artifactUnlockPopup.SetArtifactUnlockPopup(artifactId);
        _artifactUnlockPopup.Overlay.SetActive(true);
        _artifactUnlockPopup.Open();
        AudioManager.Instance?.PlaySoundEffect(SoundEffectId.ArtifactUnlock);
    }

    /// <summary>
    /// 유물 슬롯 클릭 시 아티팩트 정보창을 띄운다.
    /// </summary>
    public void ShowArtifactInfoPanel(int artifactId)
    {
        _artifactInfoPanel.SetArtifactInfoPanel(artifactId);
        _artifactInfoPanel.gameObject.SetActive(true);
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

            artifactSlot.SetArtifactSlot(artifact.Value);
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

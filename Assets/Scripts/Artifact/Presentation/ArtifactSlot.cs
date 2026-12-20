using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ArtifactSlot : MonoBehaviour
{
    [Header("디버그용")]
    [SerializeField] private ArtifactConfig _artifactConfig;

    [Header("UI")]
    public GameObject icon;
    public GameObject lockOverlay;

    [SerializeField] private ArtifactRuntime _artifactRuntime;
    public ArtifactRuntime ArtifactRuntime => _artifactRuntime;

    public void SetArtifactSlot(ArtifactRuntime artifactRuntime)
    {
        _artifactRuntime = artifactRuntime; 
        _artifactConfig = _artifactRuntime.Config;
        icon.GetComponent<Image>().sprite = artifactRuntime.Config.icon;

        GetComponent<Button>().onClick.AddListener(HandleArtifactSlotClicked);
    }

    public void HandleArtifactSlotClicked()
    {
        if(ArtifactRuntime.Data.isUnlocked)
        {
            ViewContainer.Instance.artifactView.ShowArtifactInfoPanel(_artifactConfig.artifactId);
        }
    }
}

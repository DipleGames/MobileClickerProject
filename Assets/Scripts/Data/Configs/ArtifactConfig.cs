using UnityEngine;
using System.Collections.Generic;


[CreateAssetMenu(fileName = "ArtifactConfig", menuName = "Config/ArtifactConfig")]
public class ArtifactConfig : ScriptableObject
{
    public int artifactId;
    public string artifactName;
    public string description;
    public Sprite icon;

    public ArtifactUnlockCondition condition;
    public List<ArtifactEffect> effects;
}

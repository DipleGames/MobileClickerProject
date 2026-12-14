using System;

[Serializable]
public class ArtifactData
{
    public int artifactId;
    public bool isUnlocked;
    public bool isClaimed;

    public ArtifactData(int artifactId)
    {
        this.artifactId = artifactId;
        isUnlocked = false;
        isClaimed = false;
    }
}
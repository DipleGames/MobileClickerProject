public class ArtifactRuntime
{
    public ArtifactConfig Config { get; private set; }
    public ArtifactData Data { get; private set; }

    public int Id => Config.artifactId;
    public bool IsUnlocked => Data.isUnlocked;
    public bool IsClaimed => Data.isClaimed;
    public bool CanClaim => IsUnlocked && !IsClaimed;

    public ArtifactRuntime(ArtifactConfig config, ArtifactData data)
    {
        Config = config;
        Data = data;
    }

    public bool Unlock()
    {
        if (IsUnlocked)
        {
            return false;
        }

        Data.isUnlocked = true;
        return true;
    }

    public bool Claim()
    {
        if (!CanClaim) return false;

        Data.isClaimed = true;
        return true;
    }
}
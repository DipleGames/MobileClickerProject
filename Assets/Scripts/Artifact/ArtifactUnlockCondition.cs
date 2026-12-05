using UnityEngine;
using System;

public enum ArtifactConditionType
{
    TapCount,
    BossKillCount,
    AdWatchCount,
    HighestStage,
    SkillUseCount
}

[Serializable]
public class ArtifactUnlockCondition
{
    public ArtifactConditionType conditionType;
    public double requiredValue;
}



using UnityEngine;
using System;

public enum ArtifactConditionType
{
    TapCount = 100,
    BossKillCount = 200,
    AdWatchCount = 300,
    HighestStage = 400,
    SkillUseCount = 500
}

[Serializable]
public class ArtifactUnlockCondition
{
    public ArtifactConditionType conditionType;
    public double requiredValue;
}



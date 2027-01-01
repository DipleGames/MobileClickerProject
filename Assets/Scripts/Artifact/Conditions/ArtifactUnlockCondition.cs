using System;
using UnityEngine;

public enum ArtifactConditionType
{
    TapCount = 100,
    BossKillCount = 200,
    AdWatchCount = 300,
    HighestStage = 400,
    SkillUseCount = 500,
    AttackHit = 600,
    SkillCast = 601,
    RageTap = 602,
    CurseCombination = 603,
    MarkTriggered = 604,
    RefinementLevel = 700,
    AwakeningGrade = 800,
    EssenceReceived = 900,
    GoldDropped = 1000
}

public enum ArtifactTarget
{
    Any,
    Boss,
    LayerBoss
}

[Flags]
public enum ArtifactCurses
{
    None = 0,
    Poison = 1 << (int)CurseKind.Poison,
    Bleed = 1 << (int)CurseKind.Bleed,
    Mark = 1 << (int)CurseKind.Mark,
    Shock = 1 << (int)CurseKind.Shock,
    Freeze = 1 << (int)CurseKind.Freeze,
    Death = 1 << (int)CurseKind.Death
}

[Serializable]
public class ArtifactUnlockCondition
{
    public ArtifactConditionType conditionType; // 공용 기록 또는 전투 이벤트 종류다.
    [Min(1)] public int requiredValue = 1; // 누적 횟수나 달성할 단계다.
    public DamageSource source; // 적중에 필요한 공격 출처다.
    public bool criticalOnly; // 용사 또는 정령 치명타만 인정한다.
    public ArtifactTarget target; // 보스 범위를 제한한다.
    public SkillConfig skill; // 시전에 성공해야 하는 스킬이다.
    public ArtifactCurses curses; // 모두 활성화되어야 하는 저주다.
    [Range(0, 100)] public int minRage; // 분노 게이지 하한(%)이다.
    [Range(0, 100)] public int maxHealth; // 시전 시 대상 체력 상한(%)이며 0이면 제한하지 않는다.
    [Min(0)] public int minGrade; // 정령의 최소 각성 단계다.
    [Range(1, 6)] public int curseCount = 3; // 동시에 활성화된 저주가 이 종류 수에 처음 도달해야 한다.

    public bool UsesCounter => conditionType is ArtifactConditionType.AttackHit or ArtifactConditionType.SkillCast
        or ArtifactConditionType.RageTap or ArtifactConditionType.CurseCombination or ArtifactConditionType.MarkTriggered;
}

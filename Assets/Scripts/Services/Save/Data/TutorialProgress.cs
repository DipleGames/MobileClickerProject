using System;

/// <summary>독립 훈련은 활성·완료·건너뛰기만 쓴다. 이전 V12의 진행 비트도 계속 읽는다.</summary>
[Flags]
public enum TutorialProgress
{
    Completed = 0,
    Active = 1,
    Skipped = 2,
    Attacked = 4,
    BossShown = 8,
    RetryPending = 16,
    RetryShown = 32,
    SkillUsed = 64
}

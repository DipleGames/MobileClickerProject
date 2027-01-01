/// <summary>현재 행동에서 필요한 정보만 전달하며 공격마다 객체를 생성하지 않는다.</summary>
internal readonly struct ArtifactEvent
{
    public readonly ArtifactConditionType Type; // 판정할 이벤트 종류다.
    public readonly DamageSource Source; // 실제 직격의 출처다.
    public readonly bool Critical; // 실제 치명타 여부다.
    public readonly ArtifactTarget Target; // 이번 공격이나 시전의 대상 범위다.
    public readonly SkillConfig Skill; // 사용에 성공한 스킬이다.
    public readonly ArtifactCurses Curses; // 행동 시점에 유효한 저주 집합이다.
    public readonly float Rage; // 분노 비율(0~1)이다.
    public readonly double Health; // 대상의 남은 체력 비율(0~1)이다.
    public readonly int Grade; // 정령 각성 단계다.
    public readonly int Value; // 스테이지 또는 재련의 도달 기록이다.
    public readonly int CurseCount; // 새 저주가 추가된 직후의 종류 수다.

    /// <summary>발생 시점의 상태를 담아 이후의 체력·분노 변경과 분리한다.</summary>
    public ArtifactEvent(ArtifactConditionType type, DamageSource source = default, bool critical = false,
        ArtifactTarget target = default, SkillConfig skill = null, ArtifactCurses curses = default,
        float rage = 0f, double health = 1d, int grade = 0, int curseCount = 0, int value = 0)
    {
        Type = type;
        Source = source;
        Critical = critical;
        Target = target;
        Skill = skill;
        Curses = curses;
        Rage = rage;
        Health = health;
        Grade = grade;
        CurseCount = curseCount;
        Value = value;
    }

    /// <summary>샌드백과 계층 입구를 보스 대상 조건에서 제외한다.</summary>
    internal static ArtifactTarget GetTarget(StageManager stage, Monster monster)
    {
        if (stage.IsLayerBoss)
        {
            return ArtifactTarget.LayerBoss;
        }
        return !stage.IsTraining && monster.currentMonsterData.isBoss ? ArtifactTarget.Boss : ArtifactTarget.Any;
    }
}

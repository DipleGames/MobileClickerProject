using System;

/// <summary>성공한 스킬과 시전 직전의 상태 이벤트를 수집한다.</summary>
internal sealed class SkillCollector : IArtifactCollector
{
    private Action<ArtifactEvent> _record; // 진행 기록을 한 곳에서 갱신하는 콜백이다.
    private SkillManager _skillManager; // 시전에 성공한 스킬만 집계한다.
    private StageManager _stageManager; // 스테이지 전환과 현재 전투 구역을 제공한다.
    private Monster _monster; // 처치 횟수를 집계할 공용 전투 대상이다.
    private SpiritAwakeningManager _awakening; // 현재 계정의 각성 단계를 제공한다.

    /// <summary>성공한 스킬과 시전 직전의 상태 이벤트를 연결한다.</summary>
    public void Subscribe(Action<ArtifactEvent> record)
    {
        _record = record;
        _skillManager = SkillManager.Instance;
        _stageManager = StageManager.Instance;
        _monster = _stageManager.CurrentMonster;
        _awakening = GameManager.Instance.Awakening;

        _skillManager.SkillCast += AddSkillUseCount;
    }

    /// <summary>구독 당시의 대상에서 이벤트를 해제한다.</summary>
    public void Unsubscribe()
    {
        if (_skillManager != null)
        {
            _skillManager.SkillCast -= AddSkillUseCount;
        }
    }

    /// <summary>연속 타격 스킬도 시전 한 번으로 기록하고 시전 직전의 저주와 체력으로 조합을 검사한다.</summary>
    private void AddSkillUseCount(SkillConfig skill)
    {
        _record(new ArtifactEvent(ArtifactConditionType.SkillUseCount));
        if (!_stageManager.IsInDungeon)
        {
            double health = (_monster.CurrentMonsterHP / _monster.currentMonsterData.MaxHealth).ToDouble();
            _record(new ArtifactEvent(ArtifactConditionType.SkillCast,
                target: ArtifactEvent.GetTarget(_stageManager, _monster), skill: skill,
                curses: (ArtifactCurses)_monster.Curses.GetLiveMask(), rage: RageClickManager.Instance.RageGauge,
                health: health, grade: _awakening.CurrentGrade));
        }
    }
}

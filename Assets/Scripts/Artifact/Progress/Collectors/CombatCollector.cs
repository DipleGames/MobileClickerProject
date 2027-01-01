using System;

/// <summary>기본 공격, 보스 처치, 직격과 저주 이벤트를 수집한다.</summary>
internal sealed class CombatCollector : IArtifactCollector
{
    private Action<ArtifactEvent> _record; // 진행 기록을 한 곳에서 갱신하는 콜백이다.
    private StageManager _stageManager; // 스테이지 전환과 현재 전투 구역을 제공한다.
    private Monster _monster; // 처치 횟수를 집계할 공용 전투 대상이다.
    private SpiritAwakeningManager _awakening; // 현재 계정의 각성 단계를 제공한다.

    /// <summary>기본 공격, 보스 처치, 직격과 저주 이벤트를 연결한다.</summary>
    public void Subscribe(Action<ArtifactEvent> record)
    {
        _record = record;
        _stageManager = StageManager.Instance;
        _monster = _stageManager.CurrentMonster;
        _awakening = GameManager.Instance.Awakening;

        ClickHandler.AttackTapped += AddTapCount;
        _monster.BossDefeated += AddBossKillCount;
        _monster.DamageResolved += RecordHit;
        _monster.Curses.MarkTriggered += RecordMark;
        _monster.Curses.CurseAdded += RecordCombination;
    }

    /// <summary>구독 당시의 대상에서 이벤트를 해제한다.</summary>
    public void Unsubscribe()
    {
        ClickHandler.AttackTapped -= AddTapCount;
        if (_monster != null)
        {
            _monster.BossDefeated -= AddBossKillCount;
            _monster.DamageResolved -= RecordHit;
            _monster.Curses.MarkTriggered -= RecordMark;
            _monster.Curses.CurseAdded -= RecordCombination;
        }
    }

    /// <summary>실제로 기본 공격을 시작한 터치만 기록한다. 이번 입력으로 분노가 오르기 전 값이다.</summary>
    private void AddTapCount()
    {
        _record(new ArtifactEvent(ArtifactConditionType.TapCount));
        if (!_stageManager.IsInDungeon)
        {
            _record(new ArtifactEvent(ArtifactConditionType.RageTap, rage: RageClickManager.Instance.RageGauge));
        }
    }

    /// <summary>지역 보스와 계층 보스의 처치 횟수를 합산한다.</summary>
    private void AddBossKillCount()
    {
        _record(new ArtifactEvent(ArtifactConditionType.BossKillCount));
    }

    /// <summary>실전과 샌드백의 직격만 집계한다. 차단된 타격과 지속 피해는 제외한다.</summary>
    private void RecordHit(DamageResult result)
    {
        if (!result.IsDirectHit || _stageManager.IsInDungeon)
        {
            return;
        }
        DamageRequest request = result.Request;
        bool critical = request.Type is DamageType.CriticalAttack or DamageType.SpiritCriticalAttack;
        _record(new ArtifactEvent(ArtifactConditionType.AttackHit, request.Source, critical,
            ArtifactEvent.GetTarget(_stageManager, _monster),
            curses: (ArtifactCurses)_monster.Curses.GetLiveMask(), rage: RageClickManager.Instance.RageGauge,
            grade: _awakening.CurrentGrade));
    }

    /// <summary>낙인의 열 번째 직격에서 발생한 실제 폭발만 기록한다.</summary>
    private void RecordMark(CurseEffect effect)
    {
        if (!_stageManager.IsInDungeon)
        {
            _record(new ArtifactEvent(ArtifactConditionType.MarkTriggered));
        }
    }

    /// <summary>저주가 추가되어 종류 수가 증가한 순간에만 조합을 확인한다.</summary>
    private void RecordCombination(int count)
    {
        if (!_stageManager.IsInDungeon)
        {
            _record(new ArtifactEvent(ArtifactConditionType.CurseCombination, curseCount: count));
        }
    }
}

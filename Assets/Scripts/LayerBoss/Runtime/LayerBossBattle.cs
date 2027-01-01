using BreakInfinity;

/// <summary>도전 한 번에 필요한 전투 상태를 소유하고 패턴 선택, 효과 처리와 연출을 연결한다.</summary>
public sealed class LayerBossBattle
{
    private readonly Monster _monster; // 현재 전투 대상
    private readonly LayerBossView _view; // 보스의 초상과 자세
    private readonly BossPatternView _patternView; // 예고와 상태 표시
    private BossPatternController _patterns; // 시전 중인 동작과 다음 발동 순서
    private BossDefense _defense; // 이 도전의 보스 강화와 피해 처리
    private SkillManager _skills; // 역마력을 발동할 수 있는 스킬 사용 이벤트
    private BossCounterController _counters; // 일반 패턴과 분리된 현재 대응 및 결과
    private float _elapsed; // 빙결을 제외한 보스 행동 시간

    public PartyDebuffs Debuffs { get; private set; } // 아군 입력과 전투 계산에서 조회하는 상태

    /// <summary>전투 대상과 씬에 배치된 연출을 받는다.</summary>
    public LayerBossBattle(Monster monster, LayerBossView view, BossPatternView patternView)
    {
        _monster = monster;
        _view = view;
        _patternView = patternView;
    }

    /// <summary>도전별 체력과 패턴을 준비하고 현재 초상의 표시 위치와 전투 이벤트를 연결한다.</summary>
    public void Begin(MonsterData boss, LayerBossChallenge challenge)
    {
        _patterns = new BossPatternController(challenge);
        Debuffs = new PartyDebuffs(Player.Instance, StatManager.Instance.Player);
        _counters = new BossCounterController(_monster, Debuffs, boss.MaxHealth);
        _defense = new BossDefense(_monster, boss.MaxHealth, Debuffs, challenge.HealthPatterns);
        _monster.InitializeMonster(boss, _view.Backdrop, _defense);
        _monster.HealthChanged += HandleHealthChanged;
        _skills = SkillManager.Instance;
        _skills.SkillUsed += _defense.HandleSkillUsed;
        _skills.SkillCast += _counters.HandleSkillCast;
        ClickHandler.BattleTapped += HandleTap;

        _patternView.Bind(Debuffs, _defense, challenge.Boss, _view.Portrait.rectTransform);
        _patternView.BindCounters(_counters);
        _view.BeginBattle();
    }

    /// <summary>실제 평타가 성립한 위치만 확인하여 별도의 평타나 유물 이벤트를 중복 생성하지 않는다.</summary>
    private void HandleTap(UnityEngine.EventSystems.PointerEventData input, float rage)
    {
        if (_counters.Waiting && _patternView.ContainsCounter(input))
        {
            bool chain = _counters.IsChain;
            _counters.Hit(rage);
            if (chain)
            {
                _patternView.PlayChainHit();
            }
        }
    }

    /// <summary>생존 중에만 외형을 바꾸고 통과한 체력 구간을 다음 시전 차례까지 기억한다.</summary>
    private void HandleHealthChanged(BigDouble health, BigDouble maximum)
    {
        if (health <= 0d)
        {
            return;
        }

        double ratio = (health / maximum).ToDouble();
        _patterns.RecordHealth(ratio);
        _view.UpdateHealth(ratio);
    }

    /// <summary>아군 효과는 아군 시간으로, 빙결에 멈추는 보스 모션과 예고는 보스 시간으로 갱신한다.</summary>
    public void Tick(float bossDelta, float playerDelta)
    {
        if (playerDelta <= 0f)
        {
            return;
        }

        Debuffs.Tick(playerDelta, bossDelta);
        _patternView.UpdateDebuffTimers(bossDelta);
        if (bossDelta <= 0f)
        {
            // 빙결 중에도 평타와 스킬 입력은 가능하므로 판정 위치와 결과는 갱신한다.
            if (_counters.Active)
            {
                _patternView.ShowCast(_patterns, _elapsed);
            }
            return;
        }

        _elapsed += bossDelta;
        _defense.Tick(_elapsed);
        _counters.Tick(bossDelta);
        BossPattern effect = _patterns.Tick(_elapsed, _counters);
        _view.UpdatePose(_elapsed, _patterns.Gesture, _patterns.Pose, _patterns.HasHit);
        if (effect is CounterPattern counter && !_counters.TryBegin(counter))
        {
            effect = null;
        }
        _patternView.ShowCast(_patterns, _elapsed);

        if (effect == null)
        {
            return;
        }

        if (effect is DebuffPattern debuff)
        {
            Debuffs.Apply(debuff);
        }
        else if (effect is BuffPattern buff)
        {
            _defense.Apply(buff);
        }

        _patternView.PlayImpact(effect);
    }

    /// <summary>처치, 시간 초과, 강제 이동과 씬 종료 시 전투 대상과 입력에 남은 상태를 정리한다.</summary>
    public void End()
    {
        ClickHandler.BattleTapped -= HandleTap;
        _counters.Cancel();
        if (_monster != null)
        {
            _monster.HealthChanged -= HandleHealthChanged;
            _monster.RemoveDefense(_defense);
        }
        if (_skills != null)
        {
            _skills.SkillCast -= _counters.HandleSkillCast;
            _skills.SkillUsed -= _defense.HandleSkillUsed;
        }
        if (_patternView != null)
        {
            _patternView.Unbind();
        }
        Debuffs.Clear();
    }
}

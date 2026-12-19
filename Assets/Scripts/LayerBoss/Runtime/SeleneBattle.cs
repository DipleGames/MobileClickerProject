/// <summary>세레네의 전투 준비, 체력 단계, 패턴과 종료 처리를 맡는다.</summary>
public sealed class SeleneBattle
{
    private readonly Monster _monster; // 피해와 체력 변경을 처리하는 전투 대상
    private readonly LayerBossView _view; // 세레네 초상과 명패
    private readonly SelenePatternView _patternView; // 보호막과 용사 상태 표시
    private SelenePatterns _patterns; // 도전마다 새로 시작하는 패턴 순서와 효과

    public int Phase { get; private set; } // 체력에 따른 외형 단계
    public float Elapsed { get; private set; } // 빙결을 제외한 보스 행동 시간

    /// <summary>도전 사이에 유지되는 씬 참조를 받는다.</summary>
    public SeleneBattle(Monster monster, LayerBossView view, SelenePatternView patternView)
    {
        _monster = monster;
        _view = view;
        _patternView = patternView;
    }

    /// <summary>새 보호막을 피해 처리와 패턴에 함께 연결하고 첫 자세와 스킬을 준비한다.</summary>
    public void Begin(MonsterData boss)
    {
        Elapsed = 0f;
        Phase = 0;

        var shield = new SeleneShield(boss.monsterHP);
        _monster.InitializeMonster(boss, _view.Backdrop, shield);
        _monster.HealthChanged += HandleHealthChanged;
        _patterns = new SelenePatterns(shield, Player.Instance, StatManager.Instance.Player, _patternView);

        _view.BeginBattle(Phase);
        SkillManager.Instance.ResetLayerCooldowns();
        HUDManager.Instance.ShowLayerBoss(_view.BossName);
    }

    /// <summary>빙결을 제외한 행동 시각과 패턴 적중 여부를 초상에 전달한다.</summary>
    public void Tick(float bossDelta, float playerDelta)
    {
        if (playerDelta <= 0f)
        {
            return;
        }

        Elapsed += bossDelta;
        _patterns.UpdatePatterns(Elapsed, playerDelta);
        _view.UpdatePose(Elapsed, _patterns.Current, _patterns.Pose, _patterns.HasHit);
    }

    /// <summary>한 번에 여러 구간을 넘는 피해나 회복도 최종 체력에 맞춰 표시한다.</summary>
    private void HandleHealthChanged(double currentHealth, double maxHealth)
    {
        int phase = GetHealthPhase(currentHealth, maxHealth);
        if (phase != Phase)
        {
            Phase = phase;
            _view.SetHealthPhase(phase);
        }
    }

    /// <summary>체력이 낮은 구간부터 확인해 해당하는 가장 높은 단계를 반환한다.</summary>
    private static int GetHealthPhase(double currentHealth, double maxHealth)
    {
        if (currentHealth <= maxHealth * 0.15d)
        {
            return 3;
        }
        if (currentHealth <= maxHealth * 0.40d)
        {
            return 2;
        }
        if (currentHealth <= maxHealth * 0.70d)
        {
            return 1;
        }
        return 0;
    }

    /// <summary>일반 몬스터로 교체되기 전에 체력 구독과 모든 패턴 효과를 해제한다.</summary>
    public void End()
    {
        _monster.HealthChanged -= HandleHealthChanged;
        _patterns.Clear();
        _patterns = null;
    }
}

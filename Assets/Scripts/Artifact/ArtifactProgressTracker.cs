using System;

public class ArtifactProgressTracker : SingleTon<ArtifactProgressTracker>
{
    private ArtifactProgressData _data = new(); // 유물 해금 조건에 사용하는 누적 진행도다.
    private StageManager _stageManager; // 최고 기록을 갱신할 스테이지 이동을 알린다.
    private Monster _monster; // 처치 횟수를 집계할 공용 전투 대상이다.
    private SkillManager _skillManager; // 시전에 성공한 스킬만 집계한다.
    private AdManager _adManager; // 시청 보상이 지급된 광고만 집계한다.

    public event Action<ArtifactConditionType> OnProgressChanged; // 진행도가 변경된 조건 종류를 알린다.

    public bool IsInitialized { get; private set; }
    public int HighestStage => _data.highestStage;

    /// <summary>
    /// 저장된 누적 진행도를 복원하고 첫 스테이지가 열리기 전에 유물 조건별 이벤트를 한 번만 연결한다.
    /// </summary>
    public void Initialize(ArtifactProgressData data)
    {
        _data = data ?? new ArtifactProgressData();
        if (IsInitialized)
        {
            return;
        }

        _stageManager = StageManager.Instance;
        _monster = _stageManager.CurrentMonster;
        _skillManager = SkillManager.Instance;
        _adManager = AdManager.Instance;

        ClickHandler.AttackTapped += AddTapCount;
        _stageManager.OnChangedStage += UpdateHighestStage;
        _monster.BossDefeated += AddBossKillCount;
        _skillManager.SkillUsed += AddSkillUseCount;
        if (_adManager != null)
        {
            _adManager.RewardGranted += AddAdWatchCount;
        }
        IsInitialized = true;
    }

    /// <summary>씬을 떠날 때 터치, 전투와 광고 보상에 대한 진행도 구독을 해제한다.</summary>
    protected override void OnDestroy()
    {
        ClickHandler.AttackTapped -= AddTapCount;
        if (_stageManager != null)
        {
            _stageManager.OnChangedStage -= UpdateHighestStage;
        }
        if (_monster != null)
        {
            _monster.BossDefeated -= AddBossKillCount;
        }
        if (_skillManager != null)
        {
            _skillManager.SkillUsed -= AddSkillUseCount;
        }
        if (_adManager != null)
        {
            _adManager.RewardGranted -= AddAdWatchCount;
        }
        base.OnDestroy();
    }

    /// <summary>
    /// 실제로 기본 공격을 시작한 터치만 기록한다.
    /// </summary>
    private void AddTapCount()
    {
        _data.totalTapCount++;
        OnProgressChanged?.Invoke(ArtifactConditionType.TapCount);
    }

    /// <summary>
    /// 지역 보스와 계층 보스의 처치 횟수를 합산한다.
    /// </summary>
    private void AddBossKillCount()
    {
        _data.totalBossKillCount++;
        OnProgressChanged?.Invoke(ArtifactConditionType.BossKillCount);
    }

    /// <summary>
    /// 보상을 받은 광고만 기록하고 변경된 진행도를 저장하도록 알린다.
    /// </summary>
    private void AddAdWatchCount()
    {
        _data.totalAdWatchCount++;
        OnProgressChanged?.Invoke(ArtifactConditionType.AdWatchCount);
        SaveDataChanges.Notify();
    }

    /// <summary>
    /// 연속 타격 스킬도 시전 한 번으로 기록한다.
    /// </summary>
    private void AddSkillUseCount()
    {
        _data.totalSkillUseCount++;
        OnProgressChanged?.Invoke(ArtifactConditionType.SkillUseCount);
    }

    /// <summary>
    /// 더 높은 스테이지에 도달했을 때 최고 기록을 갱신하고 조건 변경을 알린다.
    /// </summary>
    private void UpdateHighestStage(int stage)
    {
        if (stage <= _data.highestStage)
        {
            return;
        }

        _data.highestStage = stage;
        OnProgressChanged?.Invoke(ArtifactConditionType.HighestStage);
    }

    /// <summary>
    /// 조건 종류에 해당하는 현재 진행도를 반환한다.
    /// </summary>
    public double GetProgress(ArtifactConditionType type)
    {
        return type switch
        {
            ArtifactConditionType.TapCount => _data.totalTapCount,
            ArtifactConditionType.BossKillCount => _data.totalBossKillCount,
            ArtifactConditionType.AdWatchCount => _data.totalAdWatchCount,
            ArtifactConditionType.SkillUseCount => _data.totalSkillUseCount,
            ArtifactConditionType.HighestStage => _data.highestStage,
            _ => 0
        };
    }

    /// <summary>
    /// 현재 누적 진행도를 저장용 데이터로 복제한다.
    /// </summary>
    public ArtifactProgressData GetSaveData()
    {
        return new ArtifactProgressData
        {
            totalTapCount = _data.totalTapCount,
            totalBossKillCount = _data.totalBossKillCount,
            totalAdWatchCount = _data.totalAdWatchCount,
            totalSkillUseCount = _data.totalSkillUseCount,
            highestStage = _data.highestStage
        };
    }
}

/// <summary>전투 저장본에서 환생과 각인 투자를 확정하고 성공한 변경만 현재 전투에 반영한다.</summary>
internal sealed class RebirthService
{
    private readonly SaveManager _saves; // 현재 프로필의 진행 복사본을 원자적으로 저장한다.
    private readonly StageManager _stage; // 입구를 포함한 실제 진행 위치와 전투 상태를 제공한다.
    private readonly StatManager _stats; // 확정된 각인을 보관하고 영구 레벨을 적용한다.

    public RebirthProgress Progress => _stats.Rebirth;
    public int CurrentStage => _stage.CurrentStage;
    public int RewardStage => _stage.RewardStage;
    public bool IsUnlocked => Progress.count > 0 || _stage.HighestReachedStage >= RebirthConfig.Current.firstStage;
    public bool CanOpen => IsUnlocked && _stage.CanOpenRebirth;
    public string SaveBlockMessage => _saves.CloudSaveService.ProgressBlockMessage; // 자동 확인 중이거나 로비 선택이 필요할 때의 안내다.

    /// <summary>게임 씬에 속한 진행과 스탯, 현재 프로필의 저장 경로를 연결한다.</summary>
    public RebirthService(SaveManager saves, StageManager stage, StatManager stats)
    {
        _saves = saves;
        _stage = stage;
        _stats = stats;
    }

    /// <summary>저장 충돌이 없고 확인한 현재 층과 영혼석 수량이 그대로일 때만 환생을 저장한다.</summary>
    public bool TryRebirth(int confirmedStage, long confirmedReward)
    {
        if (!CanOpen || _saves.CloudSaveService.BlocksProgressChanges || CurrentStage != confirmedStage ||
            RebirthProgress.GetReward(RewardStage) != confirmedReward)
        {
            return false;
        }
        return _saves.TrySaveProgressChange(ApplyRebirth, out _);
    }

    /// <summary>진행 복사본의 정산 최고층으로 영혼석을 지급한 뒤 층, 골드와 일반 강화 레벨을 초기화한다.</summary>
    private static bool ApplyRebirth(SaveData data)
    {
        if (!data.rebirth.TryRebirth(data.currentStage, data.rewardStage, out RebirthProgress next))
        {
            return false;
        }
        data.rebirth = next;

        // 역대 최고층은 유지하고 이번 회차의 진행과 골드 정산 기준만 되돌린다.
        data.currentStage = 1;
        data.rewardStage = 1;

        // 훈련 중에는 저장 잔액에 바닥 골드도 들어 있으므로 이 값까지 함께 비운다.
        data.SetGold(0);

        // 각인으로 얻은 레벨은 일반 강화와 별도로 저장되어 다음 회차에도 적용된다.
        foreach (StatSaveData stat in data.playerStatDatas)
        {
            stat.level = 1;
        }
        foreach (StatSaveData stat in data.spiritStatDatas)
        {
            stat.level = 1;
        }

        // 스킬 해금과 장착 슬롯을 유지하려면 기존 항목에서 강화 레벨만 바꿔야 한다.
        foreach (SkillData skill in data.skillDatas)
        {
            skill.skillLevel = 1;
        }
        return true;
    }

    /// <summary>충돌 확인과 저장 선택이 끝난 뒤 저장에 성공한 각인만 전투와 강화 행에 반영한다.</summary>
    public bool TryUpgrade(Imprint type)
    {
        if (!CanOpen || _saves.CloudSaveService.BlocksProgressChanges)
        {
            return false;
        }

        if (!_saves.TrySaveProgressChange(data => data.rebirth.TryUpgrade(type), out SaveData saved))
        {
            return false;
        }

        _stats.ApplyRebirth(saved.rebirth);
        return true;
    }
}

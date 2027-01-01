using System;
using System.Collections.Generic;
using BreakInfinity;
using UnityEngine;

/// <summary>정수 광산의 입장, 제한 시간, 광맥 파괴, 보상 정산과 스테이지 복귀를 관리한다.</summary>
public sealed class EssenceMineEncounter : DungeonEncounter
{
    [SerializeField] private EssenceMineView _view; // 채굴 화면과 결과를 표시한다.
    [SerializeField] private DungeonTransition _transition; // 결과 확인 후 원래 전투로 복귀하는 화면 전환이다.
    [SerializeField] private AnimatorOverrideController _vein; // 일반 공격 대상에 적용할 광맥 모션이다.
    [SerializeField, Min(0.01f)] private float _healthMultiplier = 1f; // 분노를 제외한 예상 총 피해에 적용할 광맥 체력 배율이다.

    private readonly CombatPowerCalculator _calculator = new(); // 로비 및 HUD와 같은 전투력 산식을 사용한다.
    private readonly List<SkillRuntime> _equipped = new(6); // 입장 시점의 사용 가능한 장착 스킬이다.
    private Monster _target; // 스테이지 시스템에서 빌린 현재 전투 대상이다.
    private float _timeLeft; // 일시정지 시간을 제외한 남은 채굴 시간이다.
    private bool _mining; // 최초 종료 요청에서 먼저 해제해 같은 도전의 중복 지급을 막는다.
    private int _percent; // 마지막 피해까지 확정된 정수 단위의 채굴률이다.
    private int _rewardCount; // 이번 도전에서 완전히 채운 보상 구간 수다.

    /// <summary>채굴 중단과 결과 확인을 각각 전투 종료와 복귀에 연결한다.</summary>
    private void OnEnable()
    {
        _view.StopRequested += FinishMining;
        _view.ReturnRequested += ReturnToStage;
    }

    /// <summary>화면과 대상의 구독을 해제하고 광산 전용곡이 남아 있으면 기본 전투곡으로 복구한다.</summary>
    private void OnDisable()
    {
        _view.StopRequested -= FinishMining;
        _view.ReturnRequested -= ReturnToStage;
        UnsubscribeTarget();
        if (_target != null)
        {
            AudioManager.Instance?.RestoreGameMusic(Config.Music);
        }
    }

    /// <summary>보상이 등록된 광산만 일반 전투 또는 계층 입구에서 열고 광맥과 진행률을 초기화한다.</summary>
    protected override bool TryStartEncounter()
    {
        StageManager stage = StageManager.Instance;
        if (_target != null || !stage.CanEnterDungeon || Config == null || _vein == null)
        {
            return false;
        }

        ItemConfig reward = Config.RewardItem;
        if (reward == null || Config.MaxReward <= 0 ||
            !ItemCatalog.TryGetItem(reward.ItemId, out ItemConfig registered) || registered != reward)
        {
            Debug.LogError("정수 광산의 보상 아이템 등록과 최대 수량을 확인하세요.", Config);
            return false;
        }

        MonsterData vein = new()
        {
            monsterAOC = _vein,
            IsStationary = true,
            ImpactSound = Config.ImpactSound,
            DefeatSound = Config.DefeatSound,
            MaxHealth = CalculateVeinHealth()
        };
        if (!stage.TryEnterDungeon(vein))
        {
            return false;
        }

        ScreenShakeManager.Instance.StopShake();
        _target = stage.CurrentMonster;
        _timeLeft = Config.DurationSeconds;
        _mining = true;
        _target.DamageResolved += HandleDamageResolved;
        _target.Defeated += HandleVeinBroken;
        AudioManager.Instance?.PlayBackgroundMusic(Config.Music, Config.MusicVolume);
        _view.ShowMine(Config);
        _view.SetTime(_timeLeft);
        UpdateProgress(vein.MaxHealth, vein.MaxHealth, false);
        return true;
    }

    /// <summary>각성 보너스는 채굴에만 적용하고 광맥 체력은 분노와 각성을 제외한 기대 DPS로 정한다.</summary>
    private BigDouble CalculateVeinHealth()
    {
        SkillLoadout.Instance.CopyEquippedSkillsTo(_equipped);
        StatManager stats = StatManager.Instance;
        BigDouble dps = _calculator.Calculate(stats.Player, stats.Spirit, RefinementManager.Instance.RefineValue,
            1d, ArtifactManager.Instance.EffectSummary, _equipped, awakening: null, grade: 0);
        return BigDouble.Max(1d, dps * Config.DurationSeconds * _healthMultiplier);
    }

    /// <summary>게임 시간으로만 채굴 시간을 차감하며 광맥 빙결은 제한 시간에 영향을 주지 않는다.</summary>
    private void Update()
    {
        if (!_mining || Time.deltaTime <= 0f)
        {
            return;
        }

        _timeLeft = Mathf.Max(0f, _timeLeft - Time.deltaTime);
        _view.SetTime(_timeLeft);
        if (_timeLeft <= 0f)
        {
            FinishMining();
        }
    }

    /// <summary>저주 지속 피해도 채굴률에 반영하고 타격 파편은 직격 여부에 따라 구분한다.</summary>
    private void HandleDamageResolved(DamageResult result)
    {
        UpdateProgress(result.RemainingHealth, _target.currentMonsterData.MaxHealth, result.IsDirectHit);
    }

    /// <summary>채굴률과 보상 수량을 같은 구간 기준으로 계산하고 광맥을 파괴해야 마지막 구간을 인정한다.</summary>
    private void UpdateProgress(BigDouble remaining, BigDouble maximum, bool isDirectHit)
    {
        double progress = 1d - (remaining / maximum).ToDouble();
        _percent = remaining <= 0d ? 100 : Math.Clamp((int)Math.Floor(progress * 100 + 1e-9), 0, 99);
        int limit = Config.MaxReward;
        _rewardCount = _percent * limit / 100;
        int next = Math.Min(100, (int)Math.Ceiling(100d * (_rewardCount + 1) / limit));
        _view.SetProgress(_percent, _rewardCount, next - _percent, isDirectHit);
    }

    /// <summary>광맥 파괴 후 일반 처치 연쇄나 스테이지 증가 없이 채굴 보상을 정산한다.</summary>
    private void HandleVeinBroken(float delay, Action<Monster> nextTargetEffect)
    {
        FinishMining();
    }

    /// <summary>입장권과 정수 수량이 확정될 때만 광산 누적 기록도 함께 저장한다.</summary>
    protected override bool TryRecordReward(SaveData data, int amount)
    {
        ArtifactProgressData progress = data.artifactProgressData;
        if (progress.totalEssence > int.MaxValue - amount)
        {
            return false;
        }
        progress.totalEssence += amount;
        return true;
    }

    /// <summary>파괴·시간 만료·수동 중단 중 최초 종료 시에만 횟수와 보상을 함께 저장하고 확정된 수량을 표시한다.</summary>
    private void FinishMining()
    {
        if (!_mining)
        {
            return;
        }

        _mining = false;
        UnsubscribeTarget();
        _target.StopCombat();
        Inventory inventory = GameManager.Instance.Inventory;
        int itemId = Config.RewardItem.ItemId;
        bool granted = TrySettleEncounter(_rewardCount, out SaveData saved);
        if (granted && _rewardCount > 0)
        {
            ArtifactProgressTracker.Instance.ApplyEssenceTotal(saved.artifactProgressData.totalEssence);
        }
        int received = granted ? _rewardCount : 0;
        _view.ShowResult(_percent, received, inventory.GetCount(itemId), granted);
    }

    /// <summary>현재 대상의 피해 판정과 파괴 알림 구독을 해제한다.</summary>
    private void UnsubscribeTarget()
    {
        if (_target != null)
        {
            _target.DamageResolved -= HandleDamageResolved;
            _target.Defeated -= HandleVeinBroken;
        }
    }

    /// <summary>결과 확인 후 화면이 다시 열릴 때까지 원래 스테이지의 전투를 멈춰 둔다.</summary>
    private void ReturnToStage()
    {
        if (_mining || _target == null || _transition.IsPlaying)
        {
            return;
        }

        GameManager.Instance.PauseGame();
        _transition.Play("스테이지 복귀", null, RestoreStage, GameManager.Instance.ResumeGame);
    }

    /// <summary>화면이 가려진 동안 광산 표시와 음악을 정리하고 원래 스테이지 또는 계층 입구를 연다.</summary>
    private void RestoreStage()
    {
        _target = null;
        _view.HideMine();
        AudioManager.Instance?.RestoreGameMusic(Config.Music);
        StageManager.Instance.LeaveDungeon();
    }
}

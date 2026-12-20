using BreakInfinity;
using UnityEngine;
using System;

public class RefinementManager : SingleTon<RefinementManager>
{
    [SerializeField] private RefinementConfig _config; // 재련 확률과 배율, 무기 이미지를 제공하는 설정이다.

    [SerializeField] private int _currentLevel; // 마지막으로 결제가 끝났거나 저장에서 복원한 재련 단계다.
    public int CurrentLevel => _currentLevel;

    /// <summary>스킬 개방과 같은 최고 도달 기록으로 재련 한 번의 비용을 구한다.</summary>
    public BigDouble RefineCost
    {
        get
        {
            int highestStage = StageManager.Instance.HighestReachedStage;
            int clearedLayers = StageProgression.GetClearedLayerCount(highestStage);
            BigDouble baseGold = StatManager.Instance.Player.GoldScaling.CalculateGold(highestStage);
            return RefinementCost.Calculate(baseGold, clearedLayers, _config.EfficiencyPerLayer);
        }
    }

    public double RefineValue => _config.CalculateAttackMultiplier(CurrentLevel);
    public double NextRefineValue => _config.CalculateAttackMultiplier(CurrentLevel + 1);

    public event Action OnRefinementChanged; // 재련 단계 복원과 변경을 화면에 알린다.

    /// <summary>재련 설정에서 현재 단계의 무기 이미지를 조회한다.</summary>
    public Sprite GetCurrentWeaponImage()
    {
        return _config != null ? _config.GetWeaponImage(CurrentLevel) : null;
    }

    /// <summary>현재 재련 단계의 무기 모션을 반환한다.</summary>
    public WeaponMotion GetCurrentWeaponMotion()
    {
        return _config != null ? _config.GetWeaponMotion(CurrentLevel) : null;
    }

#if UNITY_EDITOR
    /// <summary>에디터에서 컴포넌트를 추가하거나 초기화할 때 기본 재련 설정 에셋을 연결한다.</summary>
    private void Reset()
    {
        _config = UnityEditor.AssetDatabase.LoadAssetAtPath<RefinementConfig>(
            "Assets/GameDatas/Refinement/Configs/RefinementConfig.asset");
    }
#endif

    /// <summary>현재 단계의 재련 확률을 조회하고 설정이 없거나 단계가 잘못되면 false를 반환한다.</summary>
    public bool TryGetRefinementRates(int level, out RefinementRates rates)
    {
        rates = default;
        return _config != null && _config.TryGetRates(level, out rates);
    }

    /// <summary>수동 재련을 한 번 시도하고 골드를 지불한 경우에만 바로 저장을 요청한다.</summary>
    public bool TryRefine()
    {
        if (RefineUpTo(CurrentLevel + 1, 1, out _) == 0)
        {
            return false;
        }

        SaveDataChanges.Notify();
        return true;
    }

    /// <summary>실제 시도한 만큼 결제하고 재련 결과를 반영한다. 저장 시점은 수동·자동 재련에서 정한다.</summary>
    internal int RefineUpTo(int targetLevel, int attemptLimit, out bool canContinue)
    {
        canContinue = false;
        if (targetLevel <= CurrentLevel || targetLevel > RefinementConfig.MaxLevel || attemptLimit <= 0)
        {
            return 0;
        }

        GoldManager wallet = GoldManager.Instance;
        BigDouble cost = RefineCost;
        int level = CurrentLevel;
        int attempts = 0;
        int change = 0;
        while (attempts < attemptLimit && level < targetLevel && cost * (attempts + 1) <= wallet.CurrentGold)
        {
            if (!TryGetRefinementRates(level, out RefinementRates rates))
            {
                break;
            }

            int roll = UnityEngine.Random.Range(0, RefinementRates.RollRange);
            change = rates.CalculateLevelChange(roll);
            level = Math.Max(0, level + change);
            attempts++;
        }

        if (attempts == 0 || !wallet.TrySubtractGold(cost * attempts))
        {
            return 0;
        }

        canContinue = attempts == attemptLimit && level < targetLevel && wallet.CurrentGold >= cost;
        ApplyLevel(level);
        if (attemptLimit == 1 || level == targetLevel)
        {
            AudioManager.Instance?.PlaySoundEffect(change switch
            {
                1 => SoundEffectId.RefinementSuccess,
                -1 => SoundEffectId.RefinementFailure,
                _ => SoundEffectId.RefinementMaintain
            });
        }

        OnRefinementChanged?.Invoke();
        return attempts;
    }

    /// <summary>저장된 단계를 복원하고 재련 화면에 알린다.</summary>
    public void InitializeRefinement(int level)
    {
        ApplyLevel(level);
        OnRefinementChanged?.Invoke();
    }

    /// <summary>재련 단계와 용사 공격력 배율을 함께 갱신한다.</summary>
    private void ApplyLevel(int level)
    {
        _currentLevel = level;
        StatManager.Instance.Player.Attack.SetRefineMultiplier(RefineValue);
    }
}

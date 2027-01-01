using BreakInfinity;
using UnityEngine;
using System;

public class RefinementManager : SingleTon<RefinementManager>
{
    [SerializeField] private RefinementConfig _config; // 재련 확률과 배율, 무기 이미지를 제공하는 설정이다.

    [SerializeField] private int _currentLevel; // 마지막으로 결제가 끝났거나 저장에서 복원한 재련 단계다.
    private Inventory _inventory; // 현재 프로필에서 종류별 재련석 수량을 조회하고 차감한다.

    public event System.Action<int> RefinementSettled; // 재료와 골드가 차감된 묶음에서 도달한 최고 단계다.

    public int CurrentLevel => _currentLevel;
    public ItemConfig AppliedStone { get; private set; }

    /// <summary>이번 회차의 정산 최고층으로 기본 비용을 구하고 역대 계층 돌파 수로 재련 효율을 적용한다.</summary>
    public BigDouble RefineCost
    {
        get
        {
            StageManager stage = StageManager.Instance;
            BigDouble baseGold = StatManager.Instance.Player.GoldScaling.CalculateGold(stage.RewardStage);
            int clearedLayers = StageProgression.GetClearedLayerCount(stage.HighestReachedStage);
            return RefinementCost.Calculate(baseGold, clearedLayers, _config.EfficiencyPerLayer);
        }
    }

    public double RefineValue => _config.CalculateAttackMultiplier(CurrentLevel);
    public double NextRefineValue => _config.CalculateAttackMultiplier(CurrentLevel + 1);
    public float MaxRageMultiplier => _config.GetMaxRageMultiplier(CurrentLevel);

    public event Action OnRefinementChanged; // 재련 단계와 재련석 수량, 적용 상태 변경을 화면에 알린다.

    /// <summary>재련 설정에서 현재 단계의 무기 이미지를 조회한다.</summary>
    public Sprite GetCurrentWeaponImage()
    {
        return _config != null ? _config.GetWeaponImage(CurrentLevel) : null;
    }

    public int WeaponIndex => CurrentLevel / RefinementConfig.WeaponChangeInterval;
    public bool IsInitialized => _inventory != null;

#if UNITY_EDITOR
    /// <summary>에디터에서 컴포넌트를 추가하거나 초기화할 때 기본 재련 설정 에셋을 연결한다.</summary>
    private void Reset()
    {
        _config = UnityEditor.AssetDatabase.LoadAssetAtPath<RefinementConfig>(
            "Assets/GameDatas/Refinement/Configs/RefinementConfig.asset");
    }

    /// <summary>수량 저장이 끝나면 소진된 재련석의 선택을 해제하고 재련 화면에 한 번만 알린다.</summary>
    internal void RefreshStonesForEditor()
    {
        if (AppliedStone != null && GetStoneCount(AppliedStone) == 0)
        {
            AppliedStone = null;
        }

        OnRefinementChanged?.Invoke();
    }
#endif

    /// <summary>카탈로그에 등록된 재료 중 재련 확률을 보정할 수 있는 아이템만 허용한다.</summary>
    public static bool IsRefinementStone(ItemConfig stone)
    {
        return stone != null && stone.Type == ItemType.Material && stone.Effect is IRefinementRateEffect &&
            ItemCatalog.TryGetItem(stone.ItemId, out ItemConfig registered) && registered == stone;
    }

    /// <summary>인벤토리 복원 전에는 0개로 표시하고 복원 후에는 지정한 종류의 보유량을 조회한다.</summary>
    public int GetStoneCount(ItemConfig stone)
    {
        return stone != null && _inventory != null ? _inventory.GetCount(stone.ItemId) : 0;
    }

    /// <summary>한 번에 보유한 재련석 한 종류만 적용하며 null을 받으면 적용을 해제한다.</summary>
    public void SetAppliedStone(ItemConfig stone)
    {
        if (AppliedStone == stone || (stone != null &&
            (CurrentLevel >= RefinementConfig.MaxLevel || !IsRefinementStone(stone) || GetStoneCount(stone) == 0)))
        {
            return;
        }

        AppliedStone = stone;
        OnRefinementChanged?.Invoke();
    }

    /// <summary>화면과 실제 판정에 현재 선택한 한 종류의 재련석 효과만 적용한다.</summary>
    public bool TryGetRefinementRates(int level, out RefinementRates rates)
    {
        rates = default;
        if (_config == null || !_config.TryGetRates(level, out rates))
        {
            return false;
        }

        if (AppliedStone != null && level < RefinementConfig.MaxLevel && AppliedStone.Effect is IRefinementRateEffect effect)
        {
            rates = effect.ApplyBonus(rates);
        }
        return true;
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

    /// <summary>결제한 횟수만큼 선택한 재련석을 차감하고 최고 단계를 알리며 소진 시 자동 재련을 중단한다. 저장 시점은 수동·자동 재련에서 정한다.</summary>
    internal int RefineUpTo(int targetLevel, int attemptLimit, out bool canContinue)
    {
        canContinue = false;
        if (targetLevel <= CurrentLevel || targetLevel > RefinementConfig.MaxLevel || attemptLimit <= 0)
        {
            return 0;
        }

        GoldManager wallet = GoldManager.Instance;
        BigDouble cost = RefineCost;
        ItemConfig stone = AppliedStone;
        if (stone != null)
        {
            attemptLimit = Math.Min(attemptLimit, GetStoneCount(stone));
        }
        int level = CurrentLevel;
        int highest = level;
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
            highest = Math.Max(highest, level);
            attempts++;
        }

        if (attempts == 0 || !wallet.TrySubtractGold(cost * attempts))
        {
            return 0;
        }

        if (stone != null)
        {
            if (!_inventory.TryConsume(stone.ItemId, attempts))
            {
                // 골드 차감 알림 중 재료 수량이 바뀌어 정산하지 못하면 이번 결제를 돌려준다.
                wallet.AddGold(cost * attempts);
                return 0;
            }
            if (GetStoneCount(stone) == 0 || level == RefinementConfig.MaxLevel)
            {
                AppliedStone = null;
            }
        }

        canContinue = attempts == attemptLimit && level < targetLevel && wallet.CurrentGold >= cost
            && AppliedStone == stone;
        ApplyLevel(level);
        RefinementSettled?.Invoke(highest);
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

    /// <summary>재련 단계와 인벤토리를 복원하며 이전 프로필에서 선택한 재련석은 해제한다.</summary>
    public void InitializeRefinement(int level, Inventory inventory)
    {
        _inventory = inventory;
        AppliedStone = null;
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

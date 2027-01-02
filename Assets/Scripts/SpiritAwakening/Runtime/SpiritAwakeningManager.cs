using System;
using UnityEngine;

/// <summary>한 프로필의 정령에게 먹이와 초월을 제공하고 저장이 확정된 성장 상태와 외형을 관리한다.</summary>
[Serializable]
public sealed class SpiritAwakeningManager
{
    [SerializeField] private SpiritGrowthConfig _growth; // 먹이 아이템과 단계별 성장 규칙이다.
    [SerializeField] private SpiritAwakeningEffectConfig _effectConfig; // 단계별 일반 공격력과 특수 기능 설정이다.
    [SerializeField] private SpiritAppearanceConfig _appearances; // 패널과 전투가 공유하는 0~10단계 외형이다.
    [SerializeField] private SpiritAppearanceView _spirit; // 패널을 열지 않아도 복원한 단계가 적용되는 전투 정령이다.

    private Inventory _inventory; // 현재 프로필의 재료 수량을 읽고 확정 수량만 반영한다.
    private SaveManager _save; // 일반 진행과 같은 경로로 정수와 각성 상태를 함께 저장한다.
    private SpiritAwakeningData _progress; // 마지막으로 저장한 각성 및 초월 진행도다.
    private bool _isSaving; // 저장과 수량 알림 중의 재진입을 막는다.

    public event Action Changed; // 최초 복원과 정수 수량 및 초월 변경을 패널에 알린다.
    internal event Action TranscendenceChanged; // 복원·뽑기·증폭 성공으로 전투력을 다시 계산해야 할 때 알린다.
    public event Action<int> GradeChanged; // 실제로 진화한 경우에만 새 등급을 알린다.
    public SpiritAwakeningEffects Effects { get; } = new();
    internal SpiritAwakeningEffectConfig EffectConfig => _effectConfig;
    internal SpiritTranscendenceData Transcendence => _progress.transcendence;
    internal SpiritTranscendence Catalog => Effects.Ability?.Catalog;
    internal int RollCost => Transcendence.equipped.IsEmpty ? 0 : SpiritTranscendenceRules.RerollCost;
    public int CurrentGrade => _progress.grade;
    public int FeedCount => _progress.feedCount;
    public bool IsMaxGrade => CurrentGrade >= SpiritAwakeningData.MaxGrade;
    public int RequiredFeedCount => _growth != null ? _growth.GetThreshold(CurrentGrade) : 0;
    public double EvolutionChance => _growth != null
        ? SpiritGrowthCalculator.CalculateEvolutionChance(RequiredFeedCount, _growth.EarlyEvolutionProbability) : 0d;
    public ItemConfig Essence => _growth != null ? _growth.Essence : null;
    public int EssenceCount => Essence != null && _inventory != null ? _inventory.GetCount(Essence.ItemId) : 0;
    public float FeedInterval => _growth.FeedInterval;
    public bool CanFeed => !IsMaxGrade && RequiredFeedCount > 0 && EssenceCount > 0 && _save != null &&
        ItemCatalog.TryGetItem(Essence.ItemId, out ItemConfig registered) && registered == Essence;

    /// <summary>이전 버전의 미확정 뽑기를 추가 차감 없이 장착하고 외형과 전투 기능을 복원한다.</summary>
    internal void InitializeAwakening(SpiritAwakeningData data, Inventory inventory, SaveManager save)
    {
        ReleaseAwakening();
        _progress = data;
        _progress.transcendence = SpiritTranscendenceRules.ResolveEquippedState(data.transcendence);
        _save = save;
        _inventory = inventory;
        _inventory.CountChanged += HandleItemChanged;
        ApplyCurrentAppearance();
        Effects.InitializeEffects(_effectConfig, _spirit != null ? _spirit.GetComponent<Spirit>() : null, CurrentGrade);
        ApplyTranscendence();
        GradeChanged += Effects.ActivateThroughGrade;
        TranscendenceChanged?.Invoke();
        Changed?.Invoke();
    }

    /// <summary>진행을 교체하거나 전투 씬을 떠나면 단계별 기능과 인벤토리 구독을 해제한다.</summary>
    internal void ReleaseAwakening()
    {
        GradeChanged -= Effects.ActivateThroughGrade;
        Effects.ReleaseEffects();
        if (_inventory != null)
        {
            _inventory.CountChanged -= HandleItemChanged;
            _inventory = null;
        }
    }

    /// <summary>지정한 단계에 대응하는 패널 초상화와 전투 외형을 반환한다.</summary>
    public SpiritAppearance GetAppearance(int grade)
    {
        return _appearances != null ? _appearances.GetAppearance(grade) : null;
    }

    /// <summary>복원 시 또는 진화 연출과 개발용 미리보기가 끝날 때 저장된 단계로 전투 외형을 맞춘다.</summary>
    internal void ApplyCurrentAppearance()
    {
        if (_spirit != null)
        {
            _spirit.ApplyAppearance(GetAppearance(CurrentGrade));
        }
    }

    /// <summary>채굴, 먹이 또는 개발자 설정으로 정수 수량이 바뀌면 각성 화면에 알린다.</summary>
    private void HandleItemChanged(int itemId)
    {
        if (Essence != null && itemId == Essence.ItemId)
        {
            Changed?.Invoke();
        }
    }

    /// <summary>저장 확인이 끝난 상태에서만 정수 한 개와 성장을 저장하고 진화가 확정되면 새 단계를 알린다.</summary>
    public bool TryFeed(out SpiritFeedResult result)
    {
        result = default;
        if (!CanFeed || _isSaving || _save.CloudSaveService.BlocksProgressChanges)
        {
            return false;
        }

        SpiritAwakeningData next = _progress;
        SpiritFeedResult outcome = SpiritGrowthCalculator.ApplyFeed(ref next, RequiredFeedCount, EvolutionChance, UnityEngine.Random.value);
        if (!TrySaveGrowth(next, 1))
        {
            return false;
        }
        result = outcome;
        return true;
    }

    /// <summary>첫 뽑기만 무료로 처리하고 비용과 새 장착 조합을 같은 저장에 반영한다.</summary>
    internal bool TryRollOptions()
    {
        SpiritAwakeningData next = _progress;
        int cost = RollCost;
        return CanChangeTranscendence(cost) && SpiritTranscendenceRules.TryRoll(ref next.transcendence, Catalog) &&
            TrySaveGrowth(next, cost, transcendenceChanged: true);
    }

    /// <summary>성공과 실패 모두 정수를 차감하고 저장이 완료된 시도의 결과만 반환한다. 등록된 효과 설정을 참조한다.</summary>
    internal bool TryAmplifySlot(int slot, out bool success)
    {
        success = false;
        const int cost = SpiritTranscendenceRules.AmplifyCost;
        SpiritAwakeningData next = _progress;
        if (!CanChangeTranscendence(cost) || !Catalog.HasOptions(Transcendence.equipped) ||
            !SpiritTranscendenceRules.TryAmplify(ref next.transcendence, slot, out bool upgraded) ||
            !TrySaveGrowth(next, cost, transcendenceChanged: upgraded))
        {
            return false;
        }
        success = upgraded;
        return true;
    }

    /// <summary>초월 판정 전에 해금, 정수 등록과 잔액, 저장 충돌 확인 여부를 검사한다.</summary>
    private bool CanChangeTranscendence(int cost)
    {
        return !_isSaving && IsMaxGrade && Catalog != null && _inventory != null && _save != null &&
            !_save.CloudSaveService.BlocksProgressChanges && Essence != null && EssenceCount >= cost &&
            ItemCatalog.TryGetItem(Essence.ItemId, out ItemConfig registered) && registered == Essence;
    }

    /// <summary>저장된 성장을 전투에 먼저 반영하고 뽑기 또는 증폭 성공 시 전투력 갱신을 요청한다.</summary>
    private bool TrySaveGrowth(SpiritAwakeningData next, int cost, bool transcendenceChanged = false)
    {
        _isSaving = true;
        try
        {
            int itemId = Essence.ItemId;
            int previousGrade = CurrentGrade;
            if (!_save.TrySaveProgressChange(data => TryApplyGrowth(data, itemId, cost, next), out SaveData saved))
            {
                return false;
            }

            _progress = saved.spiritAwakening;
            if (previousGrade != CurrentGrade)
            {
                GradeChanged?.Invoke(CurrentGrade);
            }
            if (IsMaxGrade)
            {
                ApplyTranscendence();
            }
            if (transcendenceChanged)
            {
                TranscendenceChanged?.Invoke();
            }
            if (cost > 0)
            {
                _inventory.ApplySavedCount(saved.itemDatas, itemId);
            }
            else
            {
                Changed?.Invoke();
            }
            return true;
        }
        finally
        {
            _isSaving = false;
        }
    }

    /// <summary>저장된 조합을 전투에 적용한다. 같은 능력을 증폭할 때는 누적을 유지한다. 등록된 효과 설정을 참조한다.</summary>
    private void ApplyTranscendence()
    {
        if (Catalog == null)
        {
            return;
        }
        SpiritTranscendenceData state = Transcendence;
        SpiritAbilityConfig ability = Catalog.GetAbilityById(state.equipped.abilityId);
        Effects.Ability.Equip(ability, state.abilityLevel);
        Effects.Mana.Bonuses = ability != null ? new SpiritTranscendenceBonuses(state, Catalog) : default;
    }

    /// <summary>저장 후보의 정수만 차감하고 무료 처리에서는 인벤토리를 다시 만들지 않는다.</summary>
    private static bool TryApplyGrowth(SaveData data, int itemId, int cost, SpiritAwakeningData next)
    {
        if (cost > 0)
        {
            Inventory candidate = new();
            candidate.RestoreItems(data.itemDatas);
            if (!candidate.TryConsume(itemId, cost))
            {
                return false;
            }
            data.itemDatas = candidate.GetSaveData();
        }
        data.spiritAwakening = next;
        return true;
    }

    /// <summary>전투 중 일반 저장에도 마지막 각성 결과를 값으로 복사한다.</summary>
    internal SpiritAwakeningData GetSaveData()
    {
        return _progress;
    }
}

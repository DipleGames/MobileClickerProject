using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>상단 전투 정보 바 가운데에 현재 성장 상태와 장착 스킬로 계산한 전투력을 표시한다.</summary>
public sealed class CombatPowerView : MonoBehaviour
{
    [SerializeField] private TMP_Text _value; // 초당 6회 탭 기준의 기대 DPS를 표시한다.
    private readonly CombatPowerCalculator _calculator = new(); // 전투력 계산 버퍼를 재사용한다.
    private readonly List<SkillRuntime> _equipped = new(6); // 비어 있는 슬롯을 제외한 장착 목록이다.
    private StatRuntime[] _stats; // 전투력에 영향을 주는 강화 레벨을 구독한다.
    private SkillManager _skills; // 스킬 강화 알림을 구독한다.
    private SkillLoadout _loadout; // 전투력에 반영할 장착 슬롯을 조회한다.
    private ArtifactManager _artifacts; // 영구 보너스와 유물 변경 알림을 제공한다.
    private RefinementManager _refinement; // 무기 배율과 최대 분노를 제공한다.
    private SpiritAwakeningManager _awakening; // 현재 단계와 공용 설정을 제공하고 진화 시 다시 계산하도록 알린다.
    private bool _dirty; // 같은 프레임의 복원과 일괄 강화를 한 번만 계산한다.

    /// <summary>스탯 등록 후 강화, 장착 완료, 각성 단계, 초월 조합과 영구 효과의 변경을 구독한다.</summary>
    private void OnEnable()
    {
        PlayerStats player = StatManager.Instance.Player;
        SpiritStats spirit = StatManager.Instance.Spirit;
        _stats = new StatRuntime[]
        {
            player.Attack, player.Ability, player.CriticalChance, player.CriticalDamage,
            spirit.Attack, spirit.AttackInterval, spirit.CriticalChance, spirit.CriticalDamage
        };
        foreach (StatRuntime stat in _stats)
        {
            stat.OnLevelChanged += RequestRefresh;
        }
        _skills = SkillManager.Instance;
        _loadout = SkillLoadout.Instance;
        _artifacts = ArtifactManager.Instance;
        _refinement = RefinementManager.Instance;
        _awakening = GameManager.Instance.Awakening;
        _awakening.GradeChanged += HandleGradeChanged;
        _awakening.TranscendenceChanged += RequestRefresh;
        _skills.OnSkillUpgraded += HandleSkillUpgraded;
        _artifacts.OnArtifactChanged += RequestRefresh;
        _refinement.OnRefinementChanged += RequestRefresh;
        _loadout.OnEquipmentChanged += RequestRefresh;
        RequestRefresh();
    }

    /// <summary>상단 패널을 닫으면 장착·각성·초월을 포함한 전투력 갱신 구독을 해제한다.</summary>
    private void OnDisable()
    {
        foreach (StatRuntime stat in _stats)
        {
            stat.OnLevelChanged -= RequestRefresh;
        }
        if (_loadout != null)
        {
            _loadout.OnEquipmentChanged -= RequestRefresh;
        }
        if (_awakening != null)
        {
            _awakening.GradeChanged -= HandleGradeChanged;
            _awakening.TranscendenceChanged -= RequestRefresh;
        }
        if (_skills != null)
        {
            _skills.OnSkillUpgraded -= HandleSkillUpgraded;
        }
        if (_artifacts != null)
        {
            _artifacts.OnArtifactChanged -= RequestRefresh;
        }
        if (_refinement != null)
        {
            _refinement.OnRefinementChanged -= RequestRefresh;
        }
    }

    /// <summary>먹이 진행도나 전투 중 마력 변화와 무관하게 진화한 프레임에 전투력을 갱신한다.</summary>
    private void HandleGradeChanged(int grade)
    {
        RequestRefresh();
    }

    /// <summary>강화한 스킬을 장착하고 있을 때만 전투력을 다시 계산한다.</summary>
    private void HandleSkillUpgraded(int skillId)
    {
        if (_loadout.GetEquippedSlotIndex(skillId) >= 0)
        {
            RequestRefresh();
        }
    }

    /// <summary>진행 복원과 슬롯 변경이 끝난 뒤 표시를 갱신하도록 예약한다.</summary>
    private void RequestRefresh()
    {
        _dirty = true;
    }

    /// <summary>장착 목록과 현재 각성 단계, 초월 조합과 증폭 단계로 표준 전투력을 갱신하고 축복과 적의 약화는 제외한다.</summary>
    private void LateUpdate()
    {
        if (!_dirty || !GameManager.Instance.IsGameInitialized)
        {
            return;
        }
        _dirty = false;
        _loadout.CopyEquippedSkillsTo(_equipped);
        StatManager stats = StatManager.Instance;
        var power = _calculator.Calculate(stats.Player, stats.Spirit, _refinement.RefineValue,
            _refinement.MaxRageMultiplier, _artifacts.EffectSummary, _equipped, _awakening.EffectConfig,
            _awakening.CurrentGrade, _awakening.Transcendence);
        _value.text = NumberFormatter.FormatUpgradeValue(power);
    }
}

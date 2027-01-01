using BreakInfinity;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;

public class SkillManager : SingleTon<SkillManager>
{
    public event System.Action<SkillConfig> SkillCast; // 쿨타임 시작에 성공한 스킬을 타격 전에 한 번 알린다.
    public event System.Action SkillUsed; // 실제로 사용에 성공한 스킬마다 한 번 알린다.
    public event System.Action<int> OnSkillPurchased; // 구매한 스킬 ID를 알린다.
    public event System.Action<int> OnSkillUpgraded; // 강화한 스킬 ID를 알린다.
    [SerializeField] private List<SkillConfig> _skillConfigs; // 목록에 표시할 순서대로 배치한 스킬 설정이다.
    private readonly Dictionary<int, SkillRuntime> _skills = new(); // 스킬 ID로 전투와 구매에 사용할 상태를 찾는다.
    private readonly List<(SkillRuntime Skill, MonsterData Target, float HitAt)> _pendingHits = new(6); // 시전 후 적중을 기다리는 스킬과 대상이다.
    private readonly List<SkillRuntime> _orderedSkills = new(); // 중복을 제외한 카드 표시 순서다.

    public IReadOnlyList<SkillRuntime> OrderedSkills => _orderedSkills;

    /// <summary>예약 적중을 비우고 현재 등록된 스킬만 설정 순서대로 복원한다.</summary>
    public void InitializeSkills(List<SkillData> savedSkillDatas)
    {
        _pendingHits.Clear();
        _skills.Clear();
        _orderedSkills.Clear();

        Dictionary<int, SkillData> savedSkills = SkillSaveMapper.IndexSavedSkills(savedSkillDatas);
        foreach (SkillConfig config in _skillConfigs)
        {
            if (config == null || !config.IsPlayable || _skills.ContainsKey(config.skillID))
            {
                continue;
            }

            savedSkills.TryGetValue(config.skillID, out SkillData saved);
            SkillData data = SkillSaveMapper.CreateSkillData(config.skillID, saved);
            SkillRuntime skill = new(config, data);
            _skills.Add(config.skillID, skill);
            _orderedSkills.Add(skill);
        }
    }

    /// <summary>현재 전투에서만 지정한 간격으로 장착 스킬의 타격을 반복한다.</summary>
    public void StartRepeatedAttack(int count, float interval, System.Action<int> attack)
    {
        StartCoroutine(RepeatAttackRoutine(count, interval, attack));
    }

    /// <summary>시전 시각에 맞춰 타격하되 한 프레임에 여러 타격을 처리하더라도 전투가 끝나는 순간 멈춘다.</summary>
    private IEnumerator RepeatAttackRoutine(int count, float interval, System.Action<int> attack)
    {
        StageManager stage = StageManager.Instance;
        int combatId = stage.CombatId;
        float start = Time.time;
        int index = 0;
        while (index < count && stage.CombatId == combatId)
        {
            if (Time.time < start + index * interval)
            {
                yield return null;
                continue;
            }
            attack(index);
            index++;
        }
    }

    /// <summary>장착 슬롯이 바뀌어도 각 스킬에 원래 대기 시간이 남도록 모두 보관하고 던전용 쿨타임을 시작한다.</summary>
    internal void BeginDungeonCooldowns()
    {
        foreach (SkillRuntime skill in _skills.Values)
        {
            skill.SuspendCooldown();
        }
    }

    /// <summary>던전 입장 직전의 스킬별 재사용 대기 시간을 복원한다.</summary>
    internal void RestoreStageCooldowns()
    {
        foreach (SkillRuntime skill in _skills.Values)
        {
            skill.ResumeCooldown();
        }
    }

    /// <summary>계층 보스가 등장하면 준비한 스킬을 모두 사용할 수 있게 한다.</summary>
    public void ResetLayerCooldowns()
    {
        foreach (SkillRuntime skill in _skills.Values)
        {
            skill.ReduceCoolTime(skill.RemainingCoolTime);
        }
    }

    /// <summary>마력 교란을 쿨타임 진행에만 반영하고 예약한 대상이 사라지거나 바뀐 타격을 취소한다.</summary>
    private void Update()
    {
        float cooldownDelta = Time.deltaTime * (StageManager.Instance?.Debuffs?.CooldownRate ?? 1f);
        foreach (SkillRuntime skill in _skills.Values)
        {
            skill.Tick(cooldownDelta);
        }

        for (int i = 0; i < _pendingHits.Count;)
        {
            var hit = _pendingHits[i];
            Monster target = StageManager.Instance.CurrentMonster;
            if (target == null || !target.IsCurrentTarget(hit.Target))
            {
                _pendingHits.RemoveAt(i);
                continue;
            }
            if (Time.time < hit.HitAt)
            {
                i++;
                continue;
            }
            _pendingHits.RemoveAt(i);
            ResolveSkillHit(hit.Skill, target);
        }
    }

    /// <summary>현재 유물과 축복으로 다음 시전에 적용할 재사용 시간 배율을 구한다.</summary>
    internal static float GetCooldownMultiplier()
    {
        double reduction = ArtifactManager.Instance?.EffectSummary.SkillCooldownReduction ?? 0d;
        float blessing = BuffManager.Instance?.GetMultiplier(BuffType.SkillCooldown) ?? 1f;
        return (float)System.Math.Max(0d, 1d - reduction) * blessing;
    }

    /// <summary>기절과 침묵, 대상과 현재 재사용 시간을 확인하고 성공한 시전을 알린 뒤 타격을 처리한다.</summary>
    public void UseSkill(int skillID)
    {
        if (Player.Instance.IsStunned || !_skills.TryGetValue(skillID, out SkillRuntime skill))
        {
            return;
        }

        if (StageManager.Instance.Debuffs?.BlocksSkill() == true)
        {
            return;
        }

        Monster target = StageManager.Instance.CurrentMonster;
        if (skill.Config.skillEffect == null || target == null || !target.CanTakeDamage)
        {
            return;
        }

        if (!skill.TryUse(GetCooldownMultiplier()))
        {
            return;
        }

        SkillCast?.Invoke(skill.Config);
        SkillUsed?.Invoke();
        SkillEffect effect = skill.Config.skillEffect;
        SkillEffectPlayer.PlayCast(skill.Config, target);
        if (effect.ImpactDelay > 0f)
        {
            _pendingHits.Add((skill, target.currentMonsterData, Time.time + effect.ImpactDelay));
        }
        else
        {
            ResolveSkillHit(skill, target);
        }
    }

    /// <summary>피해 처리로 적이 바뀌기 전에 적중 연출과 흔들림을 시작한다.</summary>
    private static void ResolveSkillHit(SkillRuntime skill, Monster target)
    {
        SkillEffect effect = skill.Config.skillEffect;
        SkillEffectPlayer.PlayInitialImpact(effect, target);
        effect.Execute(skill);
    }

    /// <summary>계층 조건과 가격을 확인하고 결제가 끝난 스킬만 습득 처리한다.</summary>
    public bool TryPurchaseSkill(int skillID)
    {
        SkillRuntime skill = GetSkill(skillID);
        if (skill == null || skill.Config == null || skill.Data.isUnlocked)
        {
            return false;
        }

        SkillPurchaseSettings settings = skill.Config.purchaseSettings;
        if (settings == null || !settings.CanPurchase(StageManager.Instance.ClearedLayerCount))
        {
            return false;
        }

        if (!GoldManager.Instance.TrySubtractGold(settings.requiredGold))
        {
            return false;
        }

        skill.Data.isUnlocked = true;
        SaveDataChanges.Notify();
        OnSkillPurchased?.Invoke(skillID);

        return true;
    }

    /// <summary>
    /// 다음 강화 비용을 확인한 뒤 결제가 성공하면 레벨을 올리고 목록에 알린다.
    /// </summary>
    public bool TryUpgradeSkill(int skillID)
    {
        SkillRuntime skill = GetSkill(skillID);
        if (skill == null || skill.Config == null || !skill.Data.isUnlocked)
        {
            return false;
        }

        SkillUpgradeSettings settings = skill.Config.upgradeSettings;
        if (settings == null || !settings.TryGetUpgradeCost(skill.Data.skillLevel, out BigDouble cost))
        {
            return false;
        }

        return UpgradeManager.Instance.TryUpgrade(cost, () =>
        {
            skill.Data.skillLevel++;
            OnSkillUpgraded?.Invoke(skillID);
        });
    }

    /// <summary>
    /// 현재 등록된 스킬의 습득 여부와 레벨만 저장용 목록에 복사한다.
    /// </summary>
    public List<SkillData> GetSkillSaveData()
    {
        List<SkillData> result = new(_skills.Count);
        foreach (SkillRuntime skill in _skills.Values)
        {
            result.Add(SkillSaveMapper.CreateSkillData(skill.Data.skillID, skill.Data));
        }
        return result;
    }

    /// <summary>등록된 스킬의 현재 상태를 찾고 알 수 없는 ID는 경고로 남긴다.</summary>
    public SkillRuntime GetSkill(int skillID)
    {
        if (_skills.TryGetValue(skillID, out SkillRuntime skill))
        {
            return skill;
        }

        Debug.LogWarning($"스킬 ID {skillID}를 찾을 수 없습니다.");
        return null;
    }
}

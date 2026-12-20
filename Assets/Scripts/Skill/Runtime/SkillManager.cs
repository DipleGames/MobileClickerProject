using System.Collections;
using UnityEngine;
using System.Collections.Generic;

public class SkillManager : SingleTon<SkillManager>
{
    public event System.Action SkillUsed; // 실제로 사용에 성공한 스킬마다 한 번 알린다.
    public event System.Action<int> OnSkillPurchased; // 구매한 스킬 ID를 알린다.
    public event System.Action<int> OnSkillUpgraded; // 강화한 스킬 ID를 알린다.
    [SerializeField] private List<SkillConfig> _skillConfigs;
    private Dictionary<int, SkillRuntime> _skills = new();
    private readonly List<(SkillRuntime Skill, MonsterData Target, float HitAt)> _pendingHits = new(6); // 시전 후 적중을 기다리는 스킬과 대상이다.


    // 읽기전용
    public List<SkillConfig> SkillConfigs => _skillConfigs;
    public Dictionary<int, SkillRuntime> Skiils => _skills;


    /// <summary>이전 공격 스킬 ID 0~5만 101~106으로 옮기고 빈 슬롯과 새 ID는 보존한다.</summary>
    public static int ResolveSavedSkillId(int id)
    {
        return id >= 0 && id <= 5 ? 101 + id : id;
    }

    /// <summary>
    /// 대기 중인 적중을 비우고 이전 ID를 변환해 저장 원본과 분리된 스킬 상태를 초기화한다.
    /// </summary>
    public void InitializeSkills(List<SkillData> savedSkillDatas)
    {
        _pendingHits.Clear();
        _skills.Clear();

        Dictionary<int, SkillData> savedDict = new();

        if (savedSkillDatas != null)
        {
            foreach (SkillData data in savedSkillDatas)
            {
                int id = ResolveSavedSkillId(data.skillID);
                if (id == data.skillID || !savedDict.ContainsKey(id))
                {
                    savedDict[id] = data;
                }
            }
        }

        foreach (SkillConfig config in _skillConfigs)
        {
            if (config == null)
            {
                continue;
            }

            if (_skills.ContainsKey(config.skillID))
            {
                continue;
            }

            SkillData data;

            // 저장된 데이터가 있으면 사용
            if (savedDict.TryGetValue(config.skillID, out SkillData savedData))
            {
                data = new SkillData
                {
                    skillID = config.skillID,
                    skillLevel = savedData.skillLevel,
                    isUnlocked = savedData.isUnlocked
                };
            }
            else
            {
                // 신규 스킬은 기본 데이터 생성
                data = new SkillData
                {
                    skillID = config.skillID,
                    skillLevel = 1,
                    isUnlocked = false
                };
            }

            SkillRuntime runtime = new SkillRuntime(config, data);

            _skills.Add(config.skillID, runtime);
        }
    }

    /// <summary>현재 전투에서만 지정한 간격으로 타격 또는 소환탄 발사를 반복한다.</summary>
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

    /// <summary>계층 보스가 등장하면 준비한 스킬을 모두 사용할 수 있게 한다.</summary>
    public void ResetLayerCooldowns()
    {
        foreach (SkillRuntime skill in _skills.Values)
        {
            skill.ReduceCoolTime(skill.RemainingCoolTime);
        }
    }

    /// <summary>마력 교란을 쿨타임 진행에만 반영하고 대상이 바뀐 예약 타격을 취소한다.</summary>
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
            if (target.IsDie || target.currentMonsterData != hit.Target)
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

    /// <summary>
    /// 상태 이상으로 막힌 시전은 쿨타임을 소비하지 않고 성공한 시전만 구독자에게 알린다.
    /// </summary>
    public void UseSkill(int skillID)
    {
        if (Player.Instance.IsStunned || !_skills.TryGetValue(skillID, out SkillRuntime skill))
        {
            return;
        }
        
        if (StageManager.Instance.Debuffs?.BlocksSkill(skill.Config.Category) == true)
        {
            return;
        }

        Monster target = StageManager.Instance.CurrentMonster;
        if (skill.Config.skillEffect == null || target == null || target.currentMonsterData == null || target.IsDie)
        {
            return;
        }

        double cooldownReduction = ArtifactManager.Instance.EffectSummary.SkillCooldownReduction;
        float cooldownMultiplier = (float)System.Math.Max(0d, 1d - cooldownReduction) * BuffManager.Instance.GetMultiplier(BuffType.SkillCooldown);
        if (!skill.TryUse(cooldownMultiplier))
        {
            return;
        }

        SkillUsed?.Invoke();
        SkillEffect effect = skill.Config.skillEffect;
        if (skill.Config.skill_SFX != null)
        {
            AudioManager.Instance?.PlaySoundEffect(skill.Config.skill_SFX);
        }
        else
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillCast);
        }
        if (skill.Config.Category == SkillCategory.Spirit)
        {
            Player.Instance.spirit.PlaySkillAnimation(skillID);
        }
        else if (skill.Config.Category == SkillCategory.Curse)
        {
            Player.Instance.PlayBuffAnimation();
        }
        else
        {
            Player.Instance.PlaySkillAnimation();
        }
        ArtifactProgressTracker.Instance.AddSkillUseCount();
        SkillEffectPlayer.PlayCast(effect, target);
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
        SkillEffectPlayer.PlayImpact(effect, target);
        ScreenShakeManager.Instance.ShakeSkill(effect.ShakeScale);
        effect.Execute(skill);
    }

    /// <summary>
    /// 구매 조건을 충족하면 골드를 차감하고 스킬을 습득한 뒤 저장 변경을 알린다.
    /// </summary>
    public bool TryPurchaseSkill(int skillID)
    {
        SkillRuntime skill = GetSkill(skillID);

        if (skill == null)
        {
            return false;
        }

        if (skill.Data.isUnlocked)
        {
            return false;
        }

        SkillPurchaseSettings settings = skill.Config.purchaseSettings;

        if (settings == null || !settings.CanPurchase(ScoreManager.Instance.CurrentScore))
        {
            return false;
        }

        if (!ScoreManager.Instance.TrySubtractGold(settings.requiredGold))
        {
            return false;
        }

        skill.Data.isUnlocked = true;
        SaveDataChanges.Notify();
        OnSkillPurchased?.Invoke(skillID);

        return true;
    }

    /// <summary>
    /// 강화 가능 여부와 비용을 확인하고 공통 업그레이드 매니저로 레벨을 올린다.
    /// </summary>
    public bool TryUpgradeSkill(int skillID)
    {
        SkillRuntime skill = GetSkill(skillID);
        if (skill == null || skill.Config == null || !skill.Data.isUnlocked)
        {
            return false;
        }

        SkillUpgradeSettings settings = skill.Config.upgradeSettings;
        if (settings == null || !settings.TryGetUpgradeCost(skill.Data.skillLevel, out double cost))
        {
            return false;
        }

        return UpgradeManager.Instance.TryUpgrade(cost, () =>
        {
            skill.Data.skillLevel++;
            OnSkillUpgraded?.Invoke(skillID);
        }, true);
    }

    /// <summary>
    /// 각 스킬의 현재 성장 상태를 저장용 데이터 목록으로 복제해 반환한다.
    /// </summary>
    public List<SkillData> GetSkillSaveData()
    {
        List<SkillData> result = new();

        foreach (SkillRuntime skill in _skills.Values)
        {
            SkillData data = new SkillData
            {
                skillID = skill.Data.skillID,
                skillLevel = skill.Data.skillLevel,
                isUnlocked = skill.Data.isUnlocked
            };

            result.Add(data);
        }

        return result;
    }

    // 스킬 런타임 상태 얻는 메서드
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

using UnityEngine;
using System.Collections.Generic;

public class SkillManager : SingleTon<SkillManager>
{
    public event System.Action<int> OnSkillPurchased; // 구매한 스킬 ID를 알린다.
    public event System.Action<int> OnSkillUpgraded; // 강화한 스킬 ID를 알린다.
    [SerializeField] private List<SkillConfig> _skillConfigs;
    private Dictionary<int, SkillRuntime> _skills = new();


    // 읽기전용
    public List<SkillConfig> SkillConfigs => _skillConfigs;
    public Dictionary<int, SkillRuntime> Skiils => _skills;


    /// <summary>
    /// 설정과 저장 데이터를 읽어 스킬의 런타임 상태를 초기화한다.
    /// </summary>
    public void InitializeSkills(List<SkillData> savedSkillDatas)
    {
        _skills.Clear();

        Dictionary<int, SkillData> savedDict = new();

        if (savedSkillDatas != null)
        {
            foreach (SkillData data in savedSkillDatas)
            {
                savedDict[data.skillID] = data;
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
                data = savedData;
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

    private void Update()
    {
        foreach (SkillRuntime skill in _skills.Values)
        {
            skill.Tick(Time.deltaTime);
        }
    }

    /// <summary>
    /// 축복·유물 쿨타임 배율로 스킬을 실행하고 이펙트와 사운드를 재생한다.
    /// </summary>
    public void UseSkill(int skillID)
    {
        if (!_skills.TryGetValue(skillID, out SkillRuntime skill))
        {
            return;
        }
        
        if (skill.Config.skillEffect == null)
        {
            return;
        }

        double cooldownReduction = ArtifactManager.Instance.EffectSummary.SkillCooldownReduction;
        float cooldownMultiplier = (float)System.Math.Max(0d, 1d - cooldownReduction) * BuffManager.Instance.GetMultiplier(BuffType.SkillCooldown);
        if (!skill.TryUse(cooldownMultiplier))
        {
            return;
        }

        SkillEffect effect = skill.Config.skillEffect;
        if (skill.Config.skill_SFX != null)
        {
            AudioManager.Instance?.PlaySoundEffect(skill.Config.skill_SFX);
        }
        else
        {
            AudioManager.Instance?.PlaySoundEffect(SoundEffectId.SkillCast);
        }
        effect.Execute(skill);
        Player.Instance.PlaySkillAnimation();
        ScreenShakeManager.Instance.Shake();
        ArtifactProgressTracker.Instance.AddSkillUseCount(); // 유물 진행도 갱신
        if (effect.effectClip != null)
        {
            PoolManager.Instance.Get<SkillEffectPlayer>().Play(effect);
        }
        Debug.Log($"{skill.Config.skillName} 사용!");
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

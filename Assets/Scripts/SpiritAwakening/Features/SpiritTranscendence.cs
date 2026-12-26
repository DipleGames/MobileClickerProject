using System;
using UnityEngine;

/// <summary>마지막 각성 단계에서 기능 부여와 증폭 콘텐츠의 접근 권한을 연다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Transcendence")]
public sealed class SpiritTranscendence : SpiritAwakeningFeature
{
    [SerializeField] private SpiritAbilityConfig[] _abilities = Array.Empty<SpiritAbilityConfig>(); // 중앙 슬롯에서 선택할 수 있는 초월 능력 목록이다.

    [SerializeField] private SpiritBonusConfig[] _bonuses = Array.Empty<SpiritBonusConfig>(); // 첫 번째와 세 번째 슬롯에서 공유하는 보조 효과 설정이다.

    /// <summary>저장 ID가 중복되거나 등록되지 않은 보조 효과는 사용할 수 없다.</summary>
    internal SpiritBonusConfig GetBonusById(int id)
    {
        SpiritBonusConfig match = null;
        foreach (SpiritBonusConfig bonus in _bonuses)
        {
            if (bonus == null || bonus.Id != id)
            {
                continue;
            }
            if (id <= 0 || match != null)
            {
                return null;
            }
            match = bonus;
        }
        return match;
    }

    /// <summary>효과 설정이 없는 조합에 정수가 소모되는 것을 막는다.</summary>
    internal bool HasOptions(SpiritOptionSet options)
    {
        return GetAbilityById(options.abilityId) != null &&
            GetBonusById(options.leftId) != null && GetBonusById(options.rightId) != null;
    }

    /// <summary>목록 배치와 무관하게 저장한 ID에 대응하는 유일한 활성 설정을 찾는다.</summary>
    internal SpiritAbilityConfig GetAbilityById(int id)
    {
        SpiritAbilityConfig match = null;
        foreach (SpiritAbilityConfig ability in _abilities)
        {
            if (ability == null || ability.Id != id)
            {
                continue;
            }
            if (id <= 0 || match != null || !ability.IsConfigured)
            {
                return null;
            }
            match = ability;
        }
        return match;
    }

    /// <summary>저장 후 복원 가능한 고유 능력 중 하나를 동일한 확률로 뽑는다.</summary>
    internal int RollAbilityId()
    {
        int count = 0;
        int id = 0;
        foreach (SpiritAbilityConfig ability in _abilities)
        {
            if (ability == null || GetAbilityById(ability.Id) == null)
            {
                continue;
            }
            count++;
            if (UnityEngine.Random.Range(0, count) == 0)
            {
                id = ability.Id;
            }
        }
        return id;
    }

    /// <summary>각성 단계 복원과 진화 시 초월 목록을 연결하고 종료 시 정리할 현재 정령의 런타임을 반환한다.</summary>
    public override IDisposable Activate(SpiritAwakeningEffects effects)
    {
        SpiritAbilityRuntime ability = effects.Ability;
        ability.Initialize(this, StageManager.Instance.CurrentMonster, effects.Mana);
        return ability;
    }
}

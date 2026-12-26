using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>프로필을 복원하거나 진화할 때 기능을 한 번씩 연결하고 평타와 마력탄의 기준 공격 배율을 제공한다.</summary>
public sealed class SpiritAwakeningEffects
{
    private readonly List<IDisposable> _activeFeatures = new(); // 전투가 끝나면 역순으로 정리할 기능별 구독이다.
    private SpiritAwakeningEffectConfig _config; // 공격과 효과 확인 창이 공유하는 단계 설정이다.
    private Spirit _spirit; // 현재 프로필의 기능을 적용할 전투 정령이다.
    private int _activeGrade; // 이미 연결된 단계의 중복 활성화를 막는다.

    public SpiritMana Mana => _spirit.Mana;
    internal SpiritAbilityRuntime Ability => _spirit != null ? _spirit.Ability : null;
    public bool IsTranscendenceUnlocked => Ability?.Catalog != null;
    public double BasicAttackMultiplier => _config != null ? _config.GetAttackMultiplier(_activeGrade) : 1d;

    /// <summary>복원된 정령과 설정을 연결하고 이미 달성한 단계의 기능을 다시 준비한다.</summary>
    internal void InitializeEffects(SpiritAwakeningEffectConfig config, Spirit spirit, int grade)
    {
        _config = config;
        _spirit = spirit;
        ActivateThroughGrade(grade);
    }

    /// <summary>활성화한 단계를 건너뛰고 전투 정령에 새 단계의 기능만 연결한다.</summary>
    internal void ActivateThroughGrade(int grade)
    {
        int target = Mathf.Min(grade, SpiritAwakeningData.MaxGrade);
        while (_activeGrade < target)
        {
            _activeGrade++;
            SpiritAwakeningFeature feature = GetFeature(_activeGrade);
            if (feature == null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"[정령 각성] {_activeGrade}단계 특수 기능 자리 활성화 (미구현) · 일반 공격력 +{GetBonusPercent(_activeGrade):0.##}%");
#endif
                continue;
            }

            IDisposable active = _spirit != null ? feature.Activate(this) : null;
            if (active != null)
            {
                _activeFeatures.Add(active);
            }
        }
    }

    /// <summary>미리보기에서도 실제 단계 설정에 기록된 총 증가율을 사용한다.</summary>
    public float GetBonusPercent(int grade)
    {
        return _config != null ? _config.GetBonusPercent(grade) : 0f;
    }

    /// <summary>단계에 등록된 기능 설정만 반환한다. 조회만으로 기능을 활성화하지 않는다.</summary>
    public SpiritAwakeningFeature GetFeature(int grade)
    {
        return _config != null ? _config.GetFeature(grade) : null;
    }

    /// <summary>프로필 교체와 전투 종료 시 이전 정령의 기능, 초월 해금과 진행 단계를 비운다.</summary>
    internal void ReleaseEffects()
    {
        for (int i = _activeFeatures.Count - 1; i >= 0; i--)
        {
            _activeFeatures[i].Dispose();
        }
        _activeFeatures.Clear();
        _activeGrade = 0;
        _config = null;
        _spirit = null;
    }
}

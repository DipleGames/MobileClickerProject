using UnityEngine;
using System;

[Serializable]
public class WeaponMotion
{
    public AnimationClip Idle;
    public AnimationClip Attack1;
    public AnimationClip Attack2;
    public AnimationClip Attack3;
    public AnimationClip Attack4;
    public AnimationClip SkillAttack;
    public AnimationClip BuffMotion;
}

[CreateAssetMenu(fileName = "RefinementConfig", menuName = "Config/RefinementConfig")]
public sealed class RefinementConfig : ScriptableObject
{
    public const int MaxLevel = RefinementRateConfig.MaxLevel; // 확률 테이블의 최종 재련 단계다.
    public const int WeaponChangeInterval = 5; // 무기 교체와 자동 재련의 기본 목표 간격이다.

    [Header("설정 값")]
    [SerializeField] private RefinementRateConfig _rateConfig; // TSV에서 가져온 단계별 확률이다.
    [SerializeField, Min(0)] private double _efficiencyPerLayer = 0.05d; // 계층을 하나 돌파할 때마다 더하는 재련 효율이다.

    [Header("재련 성공 시 공격력 증가율")]
    [SerializeField, Min(0)] private double _attackBonusPerLevel = 0.1d; // 외형이 유지되는 단계의 증가율이다.
    [SerializeField, Min(0)] private double _weaponChangeAttackBonus = 0.5d; // 외형이 바뀌는 단계에만 적용하는 증가율이다.

    [Header("무기 외형 ")]
    [SerializeField] private Sprite[] _weaponImages = new Sprite[MaxLevel / WeaponChangeInterval + 1]; // +0부터 순서대로 사용할 무기 이미지다.
    [SerializeField] private WeaponMotion[] _weaponMotions = new WeaponMotion[MaxLevel / WeaponChangeInterval + 1]; // 무기 외형별 전투 모션이다.
    public double EfficiencyPerLayer => _efficiencyPerLayer;

    /// <summary>현재 단계까지 일반 재련과 무기 교체 횟수를 나눠 누적 공격력 배율을 계산한다.</summary>
    public double CalculateAttackMultiplier(int level)
    {
        level = Math.Clamp(level, 0, MaxLevel);
        int weaponChanges = level / WeaponChangeInterval;
        int regularSteps = level - weaponChanges;
        return Math.Pow(1d + _attackBonusPerLevel, regularSteps) * Math.Pow(1d + _weaponChangeAttackBonus, weaponChanges);
    }

    /// <summary>연결된 확률 테이블에서 지정한 단계의 재련 확률을 조회한다.</summary>
    public bool TryGetRates(int level, out RefinementRates rates)
    {
        rates = default;
        return _rateConfig != null && _rateConfig.TryGetRates(level, out rates);
    }

    /// <summary>현재 무기 구간의 아이콘을 찾는다.</summary>
    public Sprite GetWeaponImage(int level)
    {
        return GetWeaponAsset(_weaponImages, level);
    }

    /// <summary>현재 무기 구간의 전투 모션을 찾는다.</summary>
    public WeaponMotion GetWeaponMotion(int level)
    {
        return GetWeaponAsset(_weaponMotions, level);
    }

    /// <summary>무기 교체 간격에 맞는 리소스를 반환한다. 아직 준비되지 않은 구간은 비워 둔다.</summary>
    private static T GetWeaponAsset<T>(T[] assets, int level) where T : class
    {
        if (assets == null || level < 0 || level > MaxLevel)
        {
            return null;
        }

        int index = level / WeaponChangeInterval;
        return index < assets.Length ? assets[index] : null;
    }
}

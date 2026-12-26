using UnityEngine;
using System;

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

    [Header("무기 단계별 최대 분노 배율")]
    [Tooltip("재련 +0, +5, +10, +15, +20, +25, +30 순서입니다.")]
    [SerializeField, Min(1f)] private float[] _maxRageMultipliers = { 3f, 4f, 5f, 6f, 8f, 14f, 25f }; // 무기별로 분노가 가득 찼을 때의 피해 배율이다.

    [Header("무기 외형 ")]
    [SerializeField] private Sprite[] _weaponImages = new Sprite[MaxLevel / WeaponChangeInterval + 1]; // +0부터 순서대로 사용할 무기 이미지다.
    public double EfficiencyPerLayer => _efficiencyPerLayer;

    /// <summary>현재 단계까지 일반 재련과 무기 교체 횟수를 나눠 누적 공격력 배율을 계산한다.</summary>
    public double CalculateAttackMultiplier(int level)
    {
        level = Math.Clamp(level, 0, MaxLevel);
        int weaponChanges = level / WeaponChangeInterval;
        int regularSteps = level - weaponChanges;
        return Math.Pow(1d + _attackBonusPerLevel, regularSteps) * Math.Pow(1d + _weaponChangeAttackBonus, weaponChanges);
    }

    /// <summary>현재 무기 구간의 최대 분노 배율을 반환한다. 뒤쪽 구간이 비어 있으면 마지막 설정값을 유지한다.</summary>
    public float GetMaxRageMultiplier(int level)
    {
        if (_maxRageMultipliers == null || _maxRageMultipliers.Length == 0)
        {
            return 3f;
        }

        int index = Math.Clamp(level, 0, MaxLevel) / WeaponChangeInterval;
        return _maxRageMultipliers[Math.Min(index, _maxRageMultipliers.Length - 1)];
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

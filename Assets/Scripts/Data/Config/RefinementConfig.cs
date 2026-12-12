using UnityEngine;

[CreateAssetMenu(fileName = "RefinementConfig", menuName = "Config/RefinementConfig")]
public sealed class RefinementConfig : ScriptableObject
{
    public const int MaxLevel = RefinementRateConfig.MaxLevel; // 확률 테이블의 최종 재련 단계다.
    private const int WeaponImageInterval = 5; // 무기 이미지가 바뀌는 단계 간격이다.

    [SerializeField] private RefinementRateConfig _rateConfig; // TSV에서 가져온 단계별 확률이다.
    [SerializeField, Min(0f)] private double _baseCost = 100d; // +0에서 +1로 재련할 때 필요한 골드다.
    [SerializeField, Min(1f)] private double _costGrowthMultiplier = 1.2d; // 단계별 비용 증가 배율이다.
    [SerializeField, Min(1f)] private float _attackMultiplier = 1f; // 단계별 공격력 배율이다.
    [SerializeField] private Sprite[] _weaponImages = new Sprite[MaxLevel / WeaponImageInterval + 1]; // +0부터 순서대로 사용할 무기 이미지다.

    public double BaseCost => _baseCost;
    public double CostGrowthMultiplier => _costGrowthMultiplier;
    public float AttackMultiplier => _attackMultiplier;

    /// <summary>연결된 확률 테이블에서 지정한 단계의 재련 확률을 조회한다.</summary>
    public bool TryGetRates(int level, out RefinementRates rates)
    {
        rates = default;
        return _rateConfig != null && _rateConfig.TryGetRates(level, out rates);
    }

    /// <summary>재련 단계가 속한 구간의 무기 이미지를 조회한다.</summary>
    public Sprite GetWeaponImage(int level)
    {
        int index = level / WeaponImageInterval;
        if (_weaponImages == null || level < 0 || level > MaxLevel || index >= _weaponImages.Length)
        {
            return null;
        }

        return _weaponImages[index];
    }
}

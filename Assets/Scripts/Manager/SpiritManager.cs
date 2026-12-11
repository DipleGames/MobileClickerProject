using UnityEngine;
using System;
using Unity.VisualScripting;

public class SpiritManager : SingleTon<SpiritManager>
{
    [Header("정령의 스펙")]
    [SerializeField, Min(0f)] private double _baseSpiritAttackPower = 10f; // 정령의 기본 공격력이다.
    [SerializeField, Min(0.1f)] private float _baseSpiritAttackInterval = 3f; // 정령의 기본 공격속도다.

    [Header("정령 강화 비용")]
    [SerializeField, Min(0f)] private double _baseAttackPowerUpgradeCost = 100d; // 정령 공격력의 첫 강화 비용이다.
    [SerializeField, Min(0f)] private double _baseAttackIntervalUpgradeCost = 100d; // 정령 공격 간격의 첫 강화 비용이다.
    private const double _upgradeCostMultiplier = 1.2d; // 강화할 때마다 비용에 적용하는 배율이다.
    private const int _maxSpiritAttackIntervalLevel = 101; // 최초 1레벨부터 100회 강화한 공격 간격 최대 레벨이다.

    [Header("정령의 현재 스펙")]
    [SerializeField] private double _currentSpritAttackPower;
    [SerializeField] private float _currentSpritAttackInterval;


    public int SpiritAttackPowerLevel { get; private set; } = 1;
    public int SpiritAttackIntervalLevel { get; private set; } = 1;
    public bool IsSpiritAttackIntervalMax => SpiritAttackIntervalLevel >= _maxSpiritAttackIntervalLevel;
    private float _buffAttackMultiplier = 1f; // 축복의 정령 공격력 배율이다.
    private float _buffSpeedMultiplier = 1f; // 축복의 정령 공격속도 배율이다.
    private double _artifactMultiplier = 1d; // 해금된 유물의 정령 공격력 배율이다.

    public event Action OnSpiritAttackPowerChange;
    public event Action OnSpiritAttackIntervalChange;

    public double SpiritAttackPowerUpgradeCost => Math.Ceiling(_baseAttackPowerUpgradeCost * Math.Pow(_upgradeCostMultiplier, SpiritAttackPowerLevel - 1));
    public double SpiritAttackIntervalUpgradeCost => Math.Ceiling(_baseAttackIntervalUpgradeCost * Math.Pow(_upgradeCostMultiplier, SpiritAttackIntervalLevel - 1));

    public double CurrentSpiritAttackPower
    {
        get
        {
            double upgradePower = _baseSpiritAttackPower * Math.Pow(1.1f, SpiritAttackPowerLevel - 1);
            _currentSpritAttackPower = upgradePower * _buffAttackMultiplier * _artifactMultiplier;
            return _currentSpritAttackPower;
        }

    }
    private const float _minimumAttackInterval = 0.1f; // 정령의 최소 공격 간격이다.
    public float CurrentSpiritAttackInterval
    {
        get
        {
            double interval = _baseSpiritAttackInterval * Math.Pow(0.95f, SpiritAttackIntervalLevel - 1);
            _currentSpritAttackInterval = Mathf.Max(_minimumAttackInterval, (float)interval / _buffSpeedMultiplier);
            return _currentSpritAttackInterval;
        }
    }

    /// <summary>
    /// 유물 공격력 배율을 교체하고 값이 달라졌을 때 표시를 갱신한다.
    /// </summary>
    public void SetArtifactMultiplier(double multiplier)
    {
        if (_artifactMultiplier == multiplier)
        {
            return;
        }

        _artifactMultiplier = multiplier;
        OnSpiritAttackPowerChange?.Invoke();
    }

    /// <summary>
    /// 축복의 정령 공격력과 공격속도 배율을 적용하고 표시를 갱신한다.
    /// </summary>
    public void SetBuffMultipliers(float attackMultiplier, float speedMultiplier)
    {
        _buffAttackMultiplier = attackMultiplier;
        _buffSpeedMultiplier = speedMultiplier;
        OnSpiritAttackPowerChange?.Invoke();
        OnSpiritAttackIntervalChange?.Invoke();
    }

    protected override void Awake()
    {
        base.Awake();
    }

    void Start()
    {
        OnSpiritAttackPowerChange += ViewContainer.Instance.menuView.UpdateSpiritAttackPowerLevelUpgradeUI;
        OnSpiritAttackIntervalChange += ViewContainer.Instance.menuView.UpdateSpiritAttackIntervalLevelUpgradeUI;
    }

    void OnDestroy()
    {
        OnSpiritAttackPowerChange -= ViewContainer.Instance.menuView.UpdateSpiritAttackPowerLevelUpgradeUI;
        OnSpiritAttackIntervalChange -= ViewContainer.Instance.menuView.UpdateSpiritAttackIntervalLevelUpgradeUI;
    }

    /// <summary>
    /// 저장된 정령 강화 레벨을 적용하고 능력치와 비용 UI를 갱신한다.
    /// </summary>
    public void SetSpiritUpgradeLevels(int attackPowerLevel, int attackIntervalLevel)
    {
        SpiritAttackPowerLevel = Math.Max(1, attackPowerLevel);
        SpiritAttackIntervalLevel = Math.Max(1, attackIntervalLevel);
        OnSpiritAttackPowerChange?.Invoke();
        OnSpiritAttackIntervalChange?.Invoke();
    }

    /// <summary>
    /// 골드가 충분하면 비용을 차감하고 정령 공격력을 강화한다.
    /// </summary>
    public void UpgradeSpiritAttackPower()
    {
        UpgradeManager.Instance.TryUpgrade(SpiritAttackPowerUpgradeCost, ApplySpiritAttackPowerUpgrade, true);
    }

    /// <summary>
    /// 최대 레벨에 도달하지 않았고 골드가 충분하면 정령 공격 간격을 강화한다.
    /// </summary>
    public void UpgradeSpiritAttackInterval()
    {
        if (IsSpiritAttackIntervalMax)
        {
            return;
        }
        UpgradeManager.Instance.TryUpgrade(SpiritAttackIntervalUpgradeCost, ApplySpiritAttackIntervalUpgrade, true);
    }

    /// <summary>
    /// 정령 공격력 레벨을 올리고 UI에 반영한다.
    /// </summary>
    private void ApplySpiritAttackPowerUpgrade()
    {
        SpiritAttackPowerLevel++;
        OnSpiritAttackPowerChange?.Invoke();
    }

    /// <summary>
    /// 정령 공격 간격 레벨을 올리고 UI에 반영한다.
    /// </summary>
    private void ApplySpiritAttackIntervalUpgrade()
    {
        SpiritAttackIntervalLevel++;
        OnSpiritAttackIntervalChange?.Invoke();
    }
}

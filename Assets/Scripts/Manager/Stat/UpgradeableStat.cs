using UnityEngine;
using System;

public abstract class UpgradeableStat<T, TConfig> : SingleTon<T>, ISaveableStat
    where T : MonoBehaviour
    where TConfig : UpgradeableConfig
{
    [SerializeField] protected TConfig _config; // config 데이터이다.
    public TConfig Config => _config; // Config 읽기 전용

    private Action _updateUI; // UI갱신 이벤트이다.
    protected abstract Action UpdateUI { get; }
    public event Action OnStatChanged;

    public int Level { get; private set; } = 1; // 강화 레벨이다.
    public abstract double CurrentValue { get; } // 현재 밸류다.
    public double UpgradeCost => CostCalculator.CalculateExponentialCost(_config.BaseUpgradeCost, _config.UpgradeCostMultiplier, Level);
    public virtual bool CanUpgrade => _config != null && Level < int.MaxValue;

    private StatManager _statManager; // 이 스탯을 등록한 게임 씬의 매니저다.

    /// <summary>게임 초기화 전에 대표 인스턴스만 등록한다.</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance == this)
        {
            _statManager = StatManager.Instance;
            _statManager.Register(_config, this);
        }
    }

    protected virtual void Start()
    {
        if (Instance != this)
        {
            return;
        }

        _updateUI = UpdateUI;
        OnStatChanged += _updateUI;
        _updateUI?.Invoke();
    }

    /// <summary>화면 갱신 구독, 현재 씬의 스탯 등록과 싱글톤 참조를 해제한다.</summary>
    protected override void OnDestroy()
    {
        if (_statManager != null)
        {
            _statManager.Unregister(_config, this);
        }
        OnStatChanged -= _updateUI;
        base.OnDestroy();
    }

    /// <summary>강화 가능한 스탯의 레벨을 올리고 변경을 알린다.</summary>
    public void Upgrade()
    {
        if (!CanUpgrade)
        {
            return;
        }

        Level++;
        NotifyStatChanged();
    }

    public void SetLevel(int level)
    {
        Level = Math.Max(1, level);
        NotifyStatChanged();
    }

    /// <summary>보정값을 교체하고 스탯별로 동일한 값의 재설정도 알릴지 결정한다.</summary>
    protected void SetModifier(ref double current, double value, bool notifyIfUnchanged = false)
    {
        if (!notifyIfUnchanged && current == value)
        {
            return;
        }

        current = value;
        NotifyStatChanged();
    }

    protected void NotifyStatChanged()
    {
        OnStatChanged?.Invoke();
    }
}

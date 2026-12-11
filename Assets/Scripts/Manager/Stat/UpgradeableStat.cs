using UnityEngine;
using System;

public abstract class UpgradeableStat<T, TConfig> : SingleTon<T>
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
    public double UpgradeCost => Math.Ceiling(_config.baseUpgradeCost * Math.Pow(_config.upgradeCostMultiplier, Level - 1)); // 현재 코스트다.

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

    protected virtual void OnDestroy()
    {
        OnStatChanged -= _updateUI;
    }

    public void Upgrade()
    {
        Level++;
        NotifyStatChanged();
    }

    public void SetLevel(int level)
    {
        Level = Math.Max(1, level);
        NotifyStatChanged();
    }

    protected void NotifyStatChanged()
    {
        OnStatChanged?.Invoke();
    }
}
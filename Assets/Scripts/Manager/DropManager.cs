using UnityEngine;
using System;


public class DropManager : SingleTon<DropManager>
{
    [SerializeField] private DropConfig _config;
    [SerializeField] private double _currentDropProb;

    public int DropLevel { get; private set; } = 1;
    public DropConfig DropConfig => _config;

    private double _pendingGold; // 현재 몬스터에서 드롭되어 아직 정산되지 않은 골드다.

    public double PendingGold => _pendingGold;
    public event Action OnGoldDropped; // 임시 골드 누적 후 바닥 동전 연출을 요청한다.
    public event Action OnDropProbChanged;
    protected override void Awake()
    {
        base.Awake();
        OnDropProbChanged += ViewManager.Instance.menuView.UpdateDropLevelUpgradeUI;
    }

    public double CurrentDropProb
    {
        get
        {
            double upgradePower = _config.baseProb + _config.dropProbBonus * DropLevel;
            _currentDropProb = upgradePower;
            return _currentDropProb;
        }
    }

    /// <summary>
    /// 드롭 강화 레벨을 올리고 확률 변경을 알린다.
    /// </summary>
    public void UpgradeDropProbability()
    {
        DropLevel++;
        OnDropProbChanged?.Invoke();
    }


    public void SetDropLevel(int level)
    {
        DropLevel = Math.Max(1, level);

        OnDropProbChanged?.Invoke();
    }

    /// <summary>
    /// 기존 타격 드롭 확률로 골드를 임시 누적하고 동전 생성 이벤트를 보낸다.
    /// </summary>
    public void DropGold(double damage)
    {
        if (damage <= 0 || double.IsNaN(damage) || double.IsInfinity(damage))
        {
            return;
        }

        bool isSuccess = UnityEngine.Random.value < CurrentDropProb / 100f;

        if (isSuccess)
        {
            _pendingGold += damage;
            OnGoldDropped?.Invoke();
        }
    }

    /// <summary>
    /// 정산할 임시 골드를 반환하고 즉시 비워 같은 골드의 중복 지급을 막는다.
    /// </summary>
    public double CollectPendingGold()
    {
        double gold = _pendingGold;
        _pendingGold = 0;
        return gold;
    }
}

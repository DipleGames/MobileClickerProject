using UnityEngine;
using System;


public class DropManager : SingleTon<DropManager>
{
    [SerializeField] private DropConfig _config;
    [SerializeField] private double _currentDropProb;

    public int DropLevel { get; private set; } = 1;
    public DropConfig DropConfig => _config;

    private double _pendingGold; // 현재 몬스터에서 드롭되어 아직 정산되지 않은 골드다.
    private float _buffGoldMultiplier = 1f; // 드롭 순간 획득량에 적용하는 축복 배율이다.
    private float _buffProbabilityMultiplier = 1f; // 드롭 확률에 적용하는 축복 배율이다.
    private double _artifactGoldMultiplier = 1d; // 드롭 순간 획득량에 적용하는 유물 배율이다.

    public double PendingGold => _pendingGold;
    public event Action OnGoldDropped; // 임시 골드 누적 후 바닥 동전 연출을 요청한다.
    public event Action OnDropProbChanged;
    protected override void Awake()
    {
        base.Awake();
        OnDropProbChanged += ViewContainer.Instance.menuView.UpdateDropLevelUpgradeUI;
    }

    public double CurrentDropProb
    {
        get
        {
            double upgradePower = _config.baseProb + _config.dropProbBonus * DropLevel;
            _currentDropProb = Math.Min(100d, upgradePower * _buffProbabilityMultiplier);
            return _currentDropProb;
        }
    }

    /// <summary>
    /// 앞으로 생성되는 골드에 사용할 유물 획득량 배율을 교체한다.
    /// </summary>
    public void SetArtifactGoldMultiplier(double multiplier)
    {
        _artifactGoldMultiplier = multiplier;
    }

    /// <summary>
    /// 축복의 획득량과 확률 배율을 적용하고 표시를 갱신한다.
    /// </summary>
    public void SetBuffMultipliers(float goldMultiplier, float probabilityMultiplier)
    {
        _buffGoldMultiplier = goldMultiplier;
        _buffProbabilityMultiplier = probabilityMultiplier;
        OnDropProbChanged?.Invoke();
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
    /// 축복 확률과 축복·유물 획득량 배율로 골드를 누적하고 동전 생성을 알린다.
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
            _pendingGold += damage * _buffGoldMultiplier * _artifactGoldMultiplier;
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

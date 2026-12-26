using BreakInfinity;
using UnityEngine;

public abstract class UpgradeableConfig : ScriptableObject
{
    [SerializeField, Min(1)] private int _statId; // 플레이어 또는 정령 그룹에서 고유한 영구 저장 ID다.
    public int StatId => _statId;
    public virtual int MaxLevel => 0;
    public abstract double BaseUpgradeCost { get; }
    public abstract double UpgradeCostMultiplier { get; }

    /// <summary>보정과 상한·하한을 적용하기 전의 레벨 수치를 계산한다.</summary>
    public abstract BigDouble CalculateLevelValue(int level);
}

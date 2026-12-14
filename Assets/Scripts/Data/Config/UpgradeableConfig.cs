using UnityEngine;

public abstract class UpgradeableConfig : ScriptableObject
{
    [SerializeField, Min(1)] private int _statId; // 플레이어 또는 정령 그룹에서 고유한 영구 저장 ID다.
    public int StatId => _statId;
    public abstract double BaseUpgradeCost { get; }
    public abstract double UpgradeCostMultiplier { get; }
}

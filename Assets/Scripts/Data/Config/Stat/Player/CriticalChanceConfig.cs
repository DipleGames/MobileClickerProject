using UnityEngine;

[CreateAssetMenu(fileName = "CriticalChanceConfig", menuName = "Config/Stat/Player/CriticalChanceConfig")]
public class CriticalChanceConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseChance = 5f;

    [Min(0)]
    public float chanceBonus = 0.5f;
}

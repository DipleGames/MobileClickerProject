using UnityEngine;

[CreateAssetMenu(fileName = "CriticalValueConfig", menuName = "Config/Stat/Player/CriticalValueConfig")]
public class CriticalValueConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseValue = 1.5f;

    [Min(0)]
    public float valueBonus = 0.02f;
}

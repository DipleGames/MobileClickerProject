using UnityEngine;

[CreateAssetMenu(fileName = "SpiritCriticalChanceConfig", menuName = "Config/Stat/Spirit/SpiritCriticalChanceConfig")]
public class SpiritCriticalChanceConfig : SpiritStatConfig
{
    [Min(0)]
    public float baseChance = 5f;

    [Min(0)]
    public float chanceBonus = 0.5f;
}

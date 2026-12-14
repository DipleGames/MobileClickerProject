using UnityEngine;

[CreateAssetMenu(fileName = "SpiritCriticalValueConfig", menuName = "Config/Stat/Spirit/SpiritCriticalValueConfig")]
public class SpiritCriticalValueConfig : SpiritStatConfig
{
    [Min(0)]
    public float baseValue = 1.5f;

    [Min(0)]
    public float valueBonus = 0.02f;
}

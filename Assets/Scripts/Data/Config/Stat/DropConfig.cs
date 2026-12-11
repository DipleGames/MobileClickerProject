using UnityEngine;

[CreateAssetMenu(fileName = "DropConfig", menuName = "Config/Stat/DropConfig")]
public class DropConfig : UpgradeableConfig
{
    [Min(0)]
    public float baseProb = 1f;

    [Min(1)]
    public float dropProbBonus = 0.1f;

}

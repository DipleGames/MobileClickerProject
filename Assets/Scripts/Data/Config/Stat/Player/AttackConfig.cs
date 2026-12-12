using UnityEngine;

[CreateAssetMenu(fileName = "AttackConfig", menuName = "Config/Stat/Player/AttackConfig")]
public class AttackConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseAttack = 10f;

    [Min(1)]
    public float attackMultiplier = 1.08f;
}

using UnityEngine;

[CreateAssetMenu(fileName = "AbilityConfig", menuName = "Config/Stat/Player/AbilityConfig")]
public class AbilityConfig : PlayerStatConfig
{
    [Min(0)]
    public float baseAbility = 50f;

    [Min(1)]
    public float abilityMultiplier = 1.15f;
}

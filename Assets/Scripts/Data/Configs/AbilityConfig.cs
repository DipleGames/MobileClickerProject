using UnityEngine;

[CreateAssetMenu(fileName = "AbilityConfig", menuName = "Config/AbilityConfig")]
public class AbilityConfig : UpgradeableConfig
{
    [Min(0)]
    public float baseAbility = 50f;

    [Min(1)]
    public float abilityMultiplier = 1.15f;
}
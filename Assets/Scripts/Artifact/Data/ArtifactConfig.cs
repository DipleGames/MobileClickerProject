using UnityEngine;
using System.Collections.Generic;

public enum ArtifactRarity
{
    Common = 0,
    Rare = 1,
    Epic = 2,
    Legendary = 3,
    Mythic = 4
}

[CreateAssetMenu(fileName = "ArtifactConfig", menuName = "Config/ArtifactConfig")]
public class ArtifactConfig : ScriptableObject
{
    public int artifactId;
    public string artifactName;
    public string description;
    public Sprite icon;
    public ArtifactRarity rarity; // 발견 연출과 보유 도감에 표시할 등급이다.

    public ArtifactUnlockCondition condition;
    public List<ArtifactEffect> effects;
}

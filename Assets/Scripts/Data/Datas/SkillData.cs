using UnityEngine;

[System.Serializable]
public class SkillData
{
    public int skillID; // 스킬 id
    public int skillLevel = 1; // 습득한 스킬의 강화 레벨이다.
    public bool isOwned = false; // 골드 구매로 스킬을 습득했는지 나타낸다.
}

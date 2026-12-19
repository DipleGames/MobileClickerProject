using UnityEngine;

public enum SkillCategory
{
    Attack = 1,
    Curse = 2,
    Spirit = 3
}

[CreateAssetMenu(fileName = "SkillConfig", menuName = "Config/SkillConfig")]
public class SkillConfig : ScriptableObject
{
    public int skillID; // 백의 자리로 계열을 구분하는 저장 ID다.
    public SkillCategory Category => (SkillCategory)(skillID / 100);
    public string skillName; // 스킬 이름
    public Sprite skillIcon; // 스킬 아이콘
    [TextArea(1,3)]
    public string skillDesc; // 스킬 설명

    public float skillCoolTime = 5f; // 스킬 쿨타임

    [Header("스킬 피해 계수")]
    public float skillMultiplier = 1.5f; // 주문력 또는 정령 공격력에 곱할 타격당 계수다.

    [Header("스킬 구매 설정")]
    public SkillPurchaseSettings purchaseSettings; // 스킬을 습득하기 위한 골드 구매 설정이다.

    [Header("스킬 강화 설정")]
    public SkillUpgradeSettings upgradeSettings = new(); // 스킬 레벨 상한과 다음 강화 비용 규칙이다.

    [Header("스킬 실행효과")]
    public SkillEffect skillEffect;

    [Header("스킬 SFX")]
    public AudioClip skill_SFX;
}

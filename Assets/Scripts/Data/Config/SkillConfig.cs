using UnityEngine;


[CreateAssetMenu(fileName = "SkillConfig", menuName = "Config/SkillConfig")]
public class SkillConfig : ScriptableObject
{
    public int skillID;
    public string skillName; // 스킬 이름
    public Sprite skillIcon; // 스킬 아이콘
    [TextArea(1,3)]
    public string skillDesc; // 스킬 설명

    public float skillCoolTime = 5f; // 스킬 쿨타임

    [Header("액티브 스킬 주문력 계수")]
    public float skillMultiplier = 1.5f; // 스킬 주문력 계수

    [Header("스킬 구매 설정")]
    public SkillPurchaseSettings purchaseSettings; // 스킬을 습득하기 위한 골드 구매 설정이다.

    [Header("스킬 강화 설정")]
    public SkillUpgradeSettings upgradeSettings = new(); // 스킬 레벨 상한과 다음 강화 비용 규칙이다.

    [Header("스킬 실행효과")]
    public SkillEffect skillEffect;

    [Header("스킬 SFX")]
    public AudioClip skill_SFX;
}

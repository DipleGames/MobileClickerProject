using BreakInfinity;
using UnityEngine;

public enum SkillCategory
{
    Attack = 1,
    Curse = 2
}

[CreateAssetMenu(fileName = "SkillConfig", menuName = "Config/SkillConfig")]
public class SkillConfig : ScriptableObject
{
    public int skillID; // 백의 자리로 계열을 구분하는 저장 ID다.
    public SkillCategory Category => (SkillCategory)(skillID / 100);
    public bool IsPlayable => Category is SkillCategory.Attack or SkillCategory.Curse;
    public string skillName; // 스킬 이름
    public Sprite skillIcon; // 스킬 아이콘
    [TextArea(1,3)]
    public string skillDesc; // 효과별 수치 자리를 포함하는 상세 패널과 팝업의 공용 설명문이다.

    public float skillCoolTime = 5f; // 스킬 쿨타임

    [Header("스킬 피해 계수")]
    public float skillMultiplier = 1.5f; // 주문력에 곱하는 1레벨 타격당 계수다.
    [Min(1)] public double damageGrowthMultiplier = 1.2d; // 한 번 강화할 때마다 타격당 계수에 곱하는 배율이다.

    [Header("스킬 구매 설정")]
    public SkillPurchaseSettings purchaseSettings; // 최초 습득에 필요한 계층 돌파 수와 골드

    [Header("스킬 강화 설정")]
    public SkillUpgradeSettings upgradeSettings = new(); // 스킬 레벨 상한과 다음 강화 비용 규칙이다.

    [Header("스킬 실행효과")]
    public SkillEffect skillEffect;

    [Header("스킬 SFX")]
    public AudioClip skill_SFX;

    /// <summary>1레벨 기본 계수에 강화 횟수만큼 피해 성장 배율을 적용한다.</summary>
    public BigDouble CalculateDamageMultiplier(int level)
    {
        return StatCalculator.CalculateExponentialValue(skillMultiplier, damageGrowthMultiplier, System.Math.Max(1, level));
    }
}

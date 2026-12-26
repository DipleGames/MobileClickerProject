using UnityEngine;

/// <summary>초월 중앙 슬롯의 표시 정보와 발동 조건, 공격 방식, 위력을 조합한다.</summary>
[CreateAssetMenu(menuName = "Config/Spirit Awakening/Transcendence Ability")]
public sealed class SpiritAbilityConfig : SpiritOptionConfig
{
    [SerializeField, Min(0)] private float _growthPercent = 10f; // 주기 피해도 조정할 수 있는 단계당 퍼센트포인트다.
    [SerializeReference] private ISpiritAbilityTrigger _trigger = new HitCountTrigger(); // 장착할 때만 구독하는 조건이다.
    [SerializeReference] private SpiritAbilityAction _action = new ProjectileAction(); // 추가타에 사용할 공격 방식이다. 본체 평타 교체에는 필요 없다.

    public override string Description
    {
        get
        {
            string text = _trigger is ISpiritDescriptionSource source
                ? source.FormatDescription(base.Description) : base.Description;
            return _action != null ? _action.FormatDescription(text) : text;
        }
    }

    internal ISpiritAbilityTrigger Trigger => _trigger;
    internal SpiritAbilityAction Action => _action;
    internal bool IsConfigured => _trigger != null && (_trigger is ISpiritBasicModifier || _action != null);

    /// <summary>소수 단위의 증폭을 반영한 피해율을 화면과 실제 공격에 동일하게 제공한다.</summary>
    public override double CalculateDamagePercent(int level)
    {
        return BasePercent + _growthPercent * Mathf.Max(0, level);
    }
}

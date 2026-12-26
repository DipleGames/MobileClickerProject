using BreakInfinity;

/// <summary>체력 차감에 앞서 이번 대상이 흡수할 수 있는 피해를 처리한다.</summary>
public interface IDamageAbsorber
{
    /// <summary>흡수한 양을 제외하고 실제 체력에서 차감할 피해를 반환한다.</summary>
    BigDouble AbsorbDamage(BigDouble damage);
}

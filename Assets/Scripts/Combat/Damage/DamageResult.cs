using BreakInfinity;

/// <summary>한 번의 공격 결과다. 피해 숫자와 실제 체력 차감, 연출 조건을 같은 판정에서 읽는다.</summary>
public readonly struct DamageResult
{
    public readonly DamageRequest Request; // 출처, 표시 방식과 처치 지연을 보존한 요청이다.
    public readonly BigDouble Damage; // 저항을 적용한 본 피해다.
    public readonly BigDouble BonusDamage; // 한 번의 직격에 따라붙은 저주 추가 피해다.
    public readonly BigDouble HealthDamage; // 보호막 또는 훈련 대상이 흡수한 뒤 체력에 전달되는 피해다.
    public readonly BigDouble RemainingHealth; // 초과 피해를 버리고 남은 체력이다.

    public BigDouble AbsorbedDamage => Damage + BonusDamage - HealthDamage;
    public bool IsDirectHit => Request.IsDirectHit && Damage > 0d;
    public bool IsLethal => RemainingHealth <= 0d;

    /// <summary>보호막 전의 두 피해 수치는 유지하고 실제 체력에는 흡수 후 피해만 반영한다.</summary>
    internal DamageResult(in DamageRequest request, BigDouble damage, BigDouble bonus, BigDouble healthDamage, BigDouble health)
    {
        Request = request;
        Damage = damage;
        BonusDamage = bonus;
        HealthDamage = healthDamage;
        RemainingHealth = BigDouble.Max(0d, health - healthDamage);
    }
}

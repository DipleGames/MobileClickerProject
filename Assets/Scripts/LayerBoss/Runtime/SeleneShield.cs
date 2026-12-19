using System;

/// <summary>세레네 한 번의 도전에서만 유지되는 태양 보호막이다.</summary>
public sealed class SeleneShield : IDamageAbsorber
{
    private const double HealthRatio = 0.10d; // 세레네의 최대 체력에서 보호막 용량으로 사용할 비율이다.
    private readonly double _capacity; // 스테이지 성장과 계층 배율이 적용된 뒤의 보호막 최대치다.
    public double Remaining { get; private set; } // 이번 시전에서 남은 흡수량이다.
    public event Action<float> RatioChanged; // 보호막 게이지에 최대치 대비 잔량을 전달한다.

    /// <summary>이번 도전의 최대 체력으로 용량만 정하고 첫 시전까지 보호막을 비워 둔다.</summary>
    public SeleneShield(double maxHealth)
    {
        _capacity = maxHealth * HealthRatio;
    }

    /// <summary>기존 잔량과 합산하지 않고 최대치까지 다시 채운다.</summary>
    public void Refill()
    {
        Remaining = _capacity;
        RatioChanged?.Invoke(1f);
    }

    /// <summary>남은 보호막부터 소진하고 초과 피해를 체력에 전달한다.</summary>
    public double AbsorbDamage(double damage)
    {
        if (Remaining <= 0d || damage <= 0d)
        {
            return damage;
        }
        double absorbed = Math.Min(Remaining, damage);
        Remaining -= absorbed;
        RatioChanged?.Invoke((float)(Remaining / _capacity));
        return damage - absorbed;
    }
}

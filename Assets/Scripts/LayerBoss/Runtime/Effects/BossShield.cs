using BreakInfinity;
using System;

/// <summary>현재 보스의 보호막을 소진하고 초과한 피해만 체력으로 넘긴다.</summary>
public sealed class BossShield : IDamageAbsorber
{
    private BigDouble _capacity; // 현재 보호막을 가득 채운 양
    public BigDouble Remaining { get; private set; } // 남은 흡수량
    public event Action<float> RatioChanged; // 보호막이 변할 때 표시할 잔량 비율

    /// <summary>기존 보호막을 이번 시전의 용량으로 교체한다.</summary>
    public void Refill(BigDouble capacity)
    {
        _capacity = capacity;
        Remaining = capacity;
        RatioChanged?.Invoke(capacity > 0d ? 1f : 0f);
    }

    /// <summary>더 큰 보호막을 깎지 않고 역마력으로 얻은 양만 상한까지 더한다.</summary>
    public void Recharge(BigDouble amount, BigDouble limit)
    {
        if (amount <= 0d || Remaining >= limit)
        {
            return;
        }
        _capacity = Remaining > 0d ? BigDouble.Max(_capacity, limit) : limit;
        Remaining = BigDouble.Min(limit, Remaining + amount);
        RatioChanged?.Invoke((float)(Remaining / _capacity).ToDouble());
    }

    /// <summary>남은 보호막부터 소진하고 초과 피해를 체력에 전달한다.</summary>
    public BigDouble AbsorbDamage(BigDouble damage)
    {
        if (Remaining <= 0d || damage <= 0d)
        {
            return damage;
        }
        BigDouble absorbed = BigDouble.Min(Remaining, damage);
        Remaining -= absorbed;
        RatioChanged?.Invoke((float)(Remaining / _capacity).ToDouble());
        return damage - absorbed;
    }
}

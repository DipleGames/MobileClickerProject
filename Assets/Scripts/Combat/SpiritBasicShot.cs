using BreakInfinity;

/// <summary>정령이 발사할 평타 한 발의 주기, 마력 충전 수, 추가 위력과 연출을 고정한다.</summary>
public readonly struct SpiritBasicShot
{
    public static readonly SpiritBasicShot Normal = new(1, 0d, null); // 일반 평타 한 발이다.
    public readonly int Weight; // 한 발로 묶인 평타 수다.
    public readonly ISpiritProjectileVisual Visual; // 별도 연출이 없으면 기본 탄환을 사용한다.
    private readonly double _extra; // 치명타나 주입을 중복 적용하지 않을 추가 공격력 비율이다.

    /// <summary>능력의 현재 증폭 계수를 포함해 발사 조건을 만든다.</summary>
    public SpiritBasicShot(int weight, double extra, ISpiritProjectileVisual visual)
    {
        Weight = weight;
        _extra = extra;
        Visual = visual;
    }

    /// <summary>응축된 평타에만 주입·폭주·치명타를 적용하고 추가 위력을 합산한다.</summary>
    internal BigDouble CalculateDamage(BigDouble power, double multiplier, BigDouble critical)
    {
        BigDouble basic = DamageCalculator.CalculateSpiritDamage(power * multiplier, critical);
        return Weight == 1 && _extra == 0d ? basic : basic * Weight + power * _extra;
    }
}

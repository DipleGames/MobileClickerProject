using BreakInfinity;

/// <summary>용사·정령 스탯과 스킬의 강화 비용을 계산한다.</summary>
public static class CostCalculator
{
    /// <summary>현재 레벨의 지수 성장 비용을 골드 단위로 올림한다.</summary>
    public static BigDouble CalculateExponentialCost(double baseCost, double multiplier, int level)
    {
        return BigDouble.Ceiling(StatCalculator.CalculateExponentialValue(baseCost, multiplier, level));
    }

    /// <summary>한 단계씩 결제할 때와 같은 올림 규칙으로 예산 안에서 살 수 있는 단계와 총액을 구한다.</summary>
    public static (int Levels, BigDouble Cost) CalculateAffordableUpgrades(
        double baseCost, double multiplier, int level, int limit, BigDouble gold)
    {
        int levels = 0;
        BigDouble total = 0;
        while (levels < limit)
        {
            BigDouble price = CalculateExponentialCost(baseCost, multiplier, level + levels);
            if (price < 0 || BigDouble.IsNaN(price) || BigDouble.IsInfinity(price))
            {
                break;
            }

            BigDouble nextTotal = total + price;
            if (nextTotal > gold)
            {
                break;
            }

            // BigDouble은 지수 17부터 올림을 생략한다. 이 구간은 한 단계씩 순회할 필요가 없다.
            int remaining = limit - levels;
            if (multiplier == 1d || price == 0 || price.Exponent >= 17)
            {
                return CalculateRemainingUpgrades(price, multiplier, levels, total, remaining, gold);
            }

            total = nextTotal;
            levels++;
        }
        return (levels, total);
    }

    /// <summary>가격이 일정하거나 올림이 필요 없는 구간에서 총액이 잔액을 넘지 않는 마지막 단계를 이분 탐색한다.</summary>
    private static (int Levels, BigDouble Cost) CalculateRemainingUpgrades(
        BigDouble price, double multiplier, int levels, BigDouble total, int remaining, BigDouble gold)
    {
        int low = 1;
        int high = remaining;
        BigDouble cost = total + price;
        while (low < high)
        {
            int count = low + (high - low + 1) / 2;
            BigDouble sum = multiplier == 1d || price == 0
                ? price * count
                : price * (BigDouble.Pow(multiplier, (long)count) - 1d) / (multiplier - 1d);
            BigDouble candidate = total + sum;
            if (candidate <= gold)
            {
                low = count;
                cost = candidate;
            }
            else
            {
                high = count - 1;
            }
        }
        return (levels + low, cost);
    }
}

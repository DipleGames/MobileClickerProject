using System;
using BreakInfinity;

public static class NumberFormatter
{
    private static readonly string[] _suffixes = { "", "K", "M", "B", "T" };

    /// <summary>큰 수를 천 단위 기호와 소수 한 자리까지 표시한다.</summary>
    public static string Format(BigDouble value)
    {
        return FormatCompact(value, "0.#");
    }

    /// <summary>인접한 강화 수치가 같은 값으로 보이지 않도록 소수 두 자리까지 표시한다.</summary>
    public static string FormatUpgradeValue(BigDouble value)
    {
        return FormatCompact(value, "0.##");
    }

    /// <summary>지수에서 단위를 바로 구하고 세 자리 이내의 표시 숫자만 계산한다.</summary>
    private static string FormatCompact(BigDouble value, string format)
    {
        if (BigDouble.IsNaN(value) || BigDouble.IsInfinity(value))
        {
            return value.ToString();
        }

        if (value.Exponent < 3)
        {
            return value.ToDouble().ToString(format);
        }

        long index = value.Exponent / 3;
        double display = value.Mantissa * Math.Pow(10, value.Exponent % 3);
        string suffix = index < _suffixes.Length
            ? _suffixes[index]
            : GetAlphabetSuffix(index - _suffixes.Length);

        return display.ToString(format) + suffix;
    }

    /// <summary>기본 단위 이후의 천 단위 순번을 aa, ab 순서로 변환한다.</summary>
    private static string GetAlphabetSuffix(long index)
    {
        index += 26;
        string suffix = "";

        do
        {
            suffix = (char)('a' + index % 26) + suffix;
            index = index / 26 - 1;
        }
        while (index >= 0);

        return suffix;
    }

    public static string FormatPercent(double value)
    {
        return $"{value:0.#}%";
    }
}

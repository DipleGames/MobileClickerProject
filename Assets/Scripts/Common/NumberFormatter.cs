using System;

public static class NumberFormatter
{
    private static readonly string[] _suffixes = { "", "K", "M", "B", "T" };

    /// <summary>기본 수치를 축약 단위와 소수 한 자리까지 표시한다.</summary>
    public static string Format(double value)
    {
        return FormatCompact(value, "0.#");
    }

    /// <summary>인접한 강화 수치가 같은 값으로 보이지 않도록 소수 두 자리까지 표시한다.</summary>
    public static string FormatUpgradeValue(double value)
    {
        return FormatCompact(value, "0.##");
    }

    /// <summary>지정한 숫자 형식에 천 단위 축약 기호를 붙인다.</summary>
    private static string FormatCompact(double value, string format)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return value.ToString();
        }

        int index = 0;

        while (Math.Abs(value) >= 1000)
        {
            value /= 1000;
            index++;
        }

        string suffix = index < _suffixes.Length
            ? _suffixes[index]
            : GetAlphabetSuffix(index - _suffixes.Length);

        return value.ToString(format) + suffix;
    }

    private static string GetAlphabetSuffix(int index)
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
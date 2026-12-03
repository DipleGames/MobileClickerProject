using System;

public static class NumberFormatter
{
    private static readonly string[] _suffixes = { "", "K", "M", "B", "T" };

    public static string Format(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return value.ToString();

        int index = 0;

        while (Math.Abs(value) >= 1000)
        {
            value /= 1000;
            index++;
        }

        string suffix = index < _suffixes.Length
            ? _suffixes[index]
            : GetAlphabetSuffix(index - _suffixes.Length);

        return $"{value:0.#}{suffix}";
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
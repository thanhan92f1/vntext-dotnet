using System.Collections.Generic;

namespace VnText;

/// <summary>Word used for a zero tens digit inside a group, as in 105.</summary>
public enum ZeroTensWord
{
    /// <summary><c>linh</c> (common in the north): "một trăm linh năm".</summary>
    Linh,

    /// <summary><c>lẻ</c> (common in the south): "một trăm lẻ năm".</summary>
    Le,
}

/// <summary>Word used for thousand.</summary>
public enum ThousandWord
{
    /// <summary><c>nghìn</c>: "hai nghìn".</summary>
    Nghin,

    /// <summary><c>ngàn</c>: "hai ngàn".</summary>
    Ngan,
}

/// <summary>Settings for <see cref="NumberToWords"/>.</summary>
public sealed class NumberWordsOptions
{
    /// <summary>Word for a zero tens digit (105 = "một trăm linh năm"). Defaults to <see cref="ZeroTensWord.Linh"/>.</summary>
    public ZeroTensWord ZeroTens { get; set; }

    /// <summary>Word for thousand. Defaults to <see cref="ThousandWord.Nghin"/>.</summary>
    public ThousandWord Thousand { get; set; }

    /// <summary>
    /// Whether a final 4 after a tens digit of 2 or more is read <c>tư</c> ("hai mươi tư") instead of
    /// <c>bốn</c> ("hai mươi bốn"). Defaults to <see langword="true"/>. 14 is always "mười bốn".
    /// </summary>
    public bool UseTuForFour { get; set; } = true;

    /// <summary>Whether the first letter of the result is upper-cased, as on invoices. Defaults to <see langword="false"/>.</summary>
    public bool Capitalize { get; set; }
}

/// <summary>
/// Spells integers and VND amounts in Vietnamese words (đọc số thành chữ).
/// </summary>
/// <remarks>
/// Follows the usual rules: <c>mười</c> for 10–19, <c>mươi</c> for the other tens, <c>mốt</c> for a
/// final 1 after a tens digit of 2 or more, <c>lăm</c> for a final 5 after any tens digit,
/// <c>tư</c> for a final 4 after a tens digit of 2 or more (configurable), <c>linh</c>/<c>lẻ</c> for an
/// empty tens digit, and "không trăm" for an empty hundreds digit inside a larger number.
/// Groups that are entirely zero are skipped, and amounts of a billion or more are read as a number of
/// <c>tỷ</c> (5 003 000 000 000 = "năm nghìn không trăm linh ba tỷ").
/// </remarks>
public static class NumberToWords
{
    private const ulong Billion = 1_000_000_000UL;

    private static readonly string[] Digits =
    {
        "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín",
    };

    private static readonly NumberWordsOptions Defaults = new NumberWordsOptions();

    /// <summary>Spells a signed integer. Negative numbers start with <c>âm</c>.</summary>
    /// <param name="number">The number to spell.</param>
    /// <param name="options">Optional dialect settings.</param>
    /// <returns>The number in words, for example "một trăm linh năm" for 105.</returns>
    public static string Convert(long number, NumberWordsOptions? options = null)
    {
        NumberWordsOptions o = options ?? Defaults;
        string words;
        if (number < 0)
        {
            // Works for long.MinValue too: -(MinValue + 1) fits in a long.
            ulong magnitude = (ulong)(-(number + 1)) + 1UL;
            words = "âm " + Read(magnitude, false, o);
        }
        else
        {
            words = Read((ulong)number, false, o);
        }

        return Finish(words, o);
    }

    /// <summary>Spells an unsigned integer.</summary>
    /// <param name="number">The number to spell.</param>
    /// <param name="options">Optional dialect settings.</param>
    /// <returns>The number in words.</returns>
    public static string Convert(ulong number, NumberWordsOptions? options = null)
    {
        NumberWordsOptions o = options ?? Defaults;
        return Finish(Read(number, false, o), o);
    }

    /// <summary>Spells an amount of Vietnamese đồng, for example "một trăm linh năm nghìn đồng".</summary>
    /// <param name="amount">The amount in đồng (VND has no minor unit in everyday use).</param>
    /// <param name="options">Optional dialect settings; set <see cref="NumberWordsOptions.Capitalize"/> for invoice style.</param>
    /// <returns>The amount in words followed by <c>đồng</c>.</returns>
    public static string ConvertVnd(long amount, NumberWordsOptions? options = null)
    {
        NumberWordsOptions o = options ?? Defaults;
        string words = amount < 0
            ? "âm " + Read((ulong)(-(amount + 1)) + 1UL, false, o)
            : Read((ulong)amount, false, o);
        return Finish(words + " đồng", o);
    }

    private static string Finish(string words, NumberWordsOptions o)
    {
        if (!o.Capitalize || words.Length == 0)
        {
            return words;
        }

        return new string(VnLetters.ToUpperChar(words[0]), 1) + words.Substring(1);
    }

    /// <param name="number">Value to read.</param>
    /// <param name="inner">True when a higher-order part has already been read, so the leading
    /// group must spell its hundreds ("không trăm").</param>
    /// <param name="o">Options.</param>
    private static string Read(ulong number, bool inner, NumberWordsOptions o)
    {
        if (number == 0)
        {
            return Digits[0];
        }

        if (number >= Billion)
        {
            ulong high = number / Billion;
            ulong low = number % Billion;
            string text = Read(high, inner, o) + " tỷ";
            return low == 0 ? text : text + " " + Read(low, true, o);
        }

        // number < 1e9: up to three groups (triệu, nghìn, units).
        int millions = (int)(number / 1_000_000UL);
        int thousands = (int)(number / 1_000UL % 1_000UL);
        int units = (int)(number % 1_000UL);
        var parts = new List<string>(6);
        bool started = inner;
        AppendGroup(parts, millions, "triệu", ref started, o);
        AppendGroup(parts, thousands, o.Thousand == ThousandWord.Ngan ? "ngàn" : "nghìn", ref started, o);
        AppendGroup(parts, units, string.Empty, ref started, o);
        return string.Join(" ", parts);
    }

    private static void AppendGroup(List<string> parts, int group, string unit, ref bool started, NumberWordsOptions o)
    {
        if (group == 0)
        {
            return;
        }

        ReadGroup(parts, group, started, o);
        if (unit.Length > 0)
        {
            parts.Add(unit);
        }

        started = true;
    }

    private static void ReadGroup(List<string> parts, int group, bool full, NumberWordsOptions o)
    {
        int hundreds = group / 100;
        int tens = group / 10 % 10;
        int ones = group % 10;
        bool hundredsRead = full || hundreds > 0;

        if (hundredsRead)
        {
            parts.Add(Digits[hundreds]);
            parts.Add("trăm");
        }

        if (tens == 0)
        {
            if (ones > 0)
            {
                if (hundredsRead)
                {
                    parts.Add(o.ZeroTens == ZeroTensWord.Le ? "lẻ" : "linh");
                }

                parts.Add(Digits[ones]);
            }

            return;
        }

        if (tens == 1)
        {
            parts.Add("mười");
            if (ones == 5)
            {
                parts.Add("lăm");
            }
            else if (ones > 0)
            {
                parts.Add(Digits[ones]);
            }

            return;
        }

        parts.Add(Digits[tens]);
        parts.Add("mươi");
        switch (ones)
        {
            case 0:
                break;
            case 1:
                parts.Add("mốt");
                break;
            case 4:
                parts.Add(o.UseTuForFour ? "tư" : Digits[4]);
                break;
            case 5:
                parts.Add("lăm");
                break;
            default:
                parts.Add(Digits[ones]);
                break;
        }
    }
}

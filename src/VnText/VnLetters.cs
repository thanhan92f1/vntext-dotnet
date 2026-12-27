using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VnText;

/// <summary>
/// Table-driven knowledge about the 134 precomposed Vietnamese vowel letters, đ/Đ and the
/// combining marks used to spell them. Everything here works without ICU, so it behaves the
/// same in globalization-invariant mode and under Native AOT.
/// </summary>
internal static class VnLetters
{
    internal const int ToneCount = 6;

    /// <summary>Vowel rows in alphabet order. Row index is used throughout the library.</summary>
    internal const string BaseVowels = "aăâeêioôơuưy";

    internal const char LowerD = 'đ';
    internal const char UpperD = 'Đ';

    // Row r, tone t lives at index r * 6 + t. Tones: ngang, huyền, sắc, hỏi, ngã, nặng.
    private const string Lower = "aàáảãạăằắẳẵặâầấẩẫậeèéẻẽẹêềếểễệiìíỉĩịoòóỏõọôồốổỗộơờớởỡợuùúủũụưừứửữựyỳýỷỹỵ";
    private const string Upper = "AÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬEÈÉẺẼẸÊỀẾỂỄỆIÌÍỈĨỊOÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢUÙÚỦŨỤƯỪỨỬỮỰYỲÝỶỸỴ";
    private const string AsciiVowels = "aaaeeiooouuy";

    // Combining marks, indexed by tone (index 0 unused).
    private const string ToneMarks = "\0\u0300\u0301\u0309\u0303\u0323";

    private static readonly Dictionary<char, int> Index = BuildIndex();

    private static Dictionary<char, int> BuildIndex()
    {
        var index = new Dictionary<char, int>(Lower.Length * 2);
        for (int i = 0; i < Lower.Length; i++)
        {
            index[Lower[i]] = i;
            index[Upper[i]] = i + Lower.Length;
        }

        return index;
    }

    internal static bool TryGetVowel(char c, out int row, out int tone, out bool upper)
    {
        if (c < 'A' || !Index.TryGetValue(c, out int code))
        {
            row = 0;
            tone = 0;
            upper = false;
            return false;
        }

        upper = code >= Lower.Length;
        if (upper)
        {
            code -= Lower.Length;
        }

        row = code / ToneCount;
        tone = code % ToneCount;
        return true;
    }

    internal static char Vowel(int row, int tone, bool upper)
    {
        return (upper ? Upper : Lower)[(row * ToneCount) + tone];
    }

    internal static char AsciiBase(int row, bool upper)
    {
        char c = AsciiVowels[row];
        return upper ? (char)(c - 32) : c;
    }

    /// <summary>True for ă, â, ê, ô, ơ and ư (vowels carrying a breve, circumflex or horn).</summary>
    internal static bool IsModifiedRow(int row)
    {
        return row is 1 or 2 or 4 or 7 or 8 or 10;
    }

    internal static int ToneFromMark(char mark)
    {
        switch (mark)
        {
            case '\u0300':
            case '\u0340': // deprecated COMBINING GRAVE TONE MARK
                return 1;
            case '\u0301':
            case '\u0341': // deprecated COMBINING ACUTE TONE MARK
                return 2;
            case '\u0309':
                return 3;
            case '\u0303':
                return 4;
            case '\u0323':
                return 5;
            default:
                return 0;
        }
    }

    /// <summary>Returns the new row when <paramref name="mark"/> turns a plain vowel into ă, â, ê, ô, ơ or ư; otherwise -1.</summary>
    internal static int ApplyModifier(int row, char mark)
    {
        switch (mark)
        {
            case '\u0306': // breve
                return row == 0 ? 1 : -1;
            case '\u0302': // circumflex
                return row switch
                {
                    0 => 2,
                    3 => 4,
                    6 => 7,
                    _ => -1,
                };
            case '\u031B': // horn
                return row switch
                {
                    6 => 8,
                    9 => 10,
                    _ => -1,
                };
            default:
                return -1;
        }
    }

    private static char ModifierMark(int row)
    {
        return row switch
        {
            1 => '\u0306',
            2 or 4 or 7 => '\u0302',
            8 or 10 => '\u031B',
            _ => '\0',
        };
    }

    private static int CombiningClass(char mark)
    {
        return mark switch
        {
            '\u031B' => 216,
            '\u0323' => 220,
            _ => 230,
        };
    }

    private static bool MayNeedComposition(string text)
    {
        foreach (char c in text)
        {
            if (c >= '\u0300' && c <= '\u036F')
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Composes Vietnamese letters written with combining marks (NFD, or the mixed form produced by
    /// Windows-1258 era software) into single precomposed code points. Other text is left untouched.
    /// </summary>
    internal static string Compose(string text)
    {
        if (!MayNeedComposition(text))
        {
            return text;
        }

        var sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            char c = text[i];
            if (!TryGetVowel(c, out int row, out int tone, out bool upper))
            {
                sb.Append(c);
                i++;
                continue;
            }

            int j = i + 1;
            StringBuilder? leftover = null;
            while (j < text.Length && CharUnicodeInfo.GetUnicodeCategory(text[j]) == UnicodeCategory.NonSpacingMark)
            {
                char mark = text[j];
                int newRow = ApplyModifier(row, mark);
                int markTone = ToneFromMark(mark);
                if (newRow >= 0)
                {
                    row = newRow;
                }
                else if (markTone > 0 && tone == 0)
                {
                    tone = markTone;
                }
                else
                {
                    leftover ??= new StringBuilder();
                    leftover.Append(mark);
                }

                j++;
            }

            sb.Append(Vowel(row, tone, upper));
            if (leftover != null)
            {
                sb.Append(leftover.ToString());
            }

            i = j;
        }

        return sb.ToString();
    }

    /// <summary>
    /// Writes every Vietnamese vowel as an ASCII base letter followed by combining marks in canonical
    /// order (the same result as Unicode NFD for these letters).
    /// </summary>
    internal static string Decompose(string text)
    {
        string composed = Compose(text);
        var sb = new StringBuilder(composed.Length + 8);
        foreach (char c in composed)
        {
            if (!TryGetVowel(c, out int row, out int tone, out bool upper))
            {
                sb.Append(c);
                continue;
            }

            sb.Append(AsciiBase(row, upper));
            char modifier = ModifierMark(row);
            char toneMark = ToneMarks[tone];
            if (modifier != '\0' && toneMark != '\0')
            {
                if (CombiningClass(toneMark) < CombiningClass(modifier))
                {
                    sb.Append(toneMark).Append(modifier);
                }
                else
                {
                    sb.Append(modifier).Append(toneMark);
                }
            }
            else if (modifier != '\0')
            {
                sb.Append(modifier);
            }
            else if (toneMark != '\0')
            {
                sb.Append(toneMark);
            }
        }

        return sb.ToString();
    }

    internal static char ToLowerChar(char c)
    {
        if (TryGetVowel(c, out int row, out int tone, out _))
        {
            return Vowel(row, tone, false);
        }

        return c == UpperD ? LowerD : char.ToLowerInvariant(c);
    }

    internal static char ToUpperChar(char c)
    {
        if (TryGetVowel(c, out int row, out int tone, out _))
        {
            return Vowel(row, tone, true);
        }

        return c == LowerD ? UpperD : char.ToUpperInvariant(c);
    }

    internal static string ToLower(string text)
    {
        var chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            chars[i] = ToLowerChar(chars[i]);
        }

        return new string(chars);
    }
}

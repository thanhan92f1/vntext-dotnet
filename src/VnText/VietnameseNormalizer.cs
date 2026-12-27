using System.Collections.Generic;
using System.Text;

namespace VnText;

/// <summary>
/// Where the tone mark goes in the open syllables <c>oa</c>, <c>oe</c> and <c>uy</c>.
/// </summary>
public enum ToneMarkStyle
{
    /// <summary>Old style: the mark sits on the first vowel, as in <c>hòa</c>, <c>khỏe</c>, <c>thủy</c>.</summary>
    Traditional,

    /// <summary>New style: the mark sits on the second (main) vowel, as in <c>hoà</c>, <c>khoẻ</c>, <c>thuỷ</c>.</summary>
    Modern,
}

/// <summary>
/// Unicode and spelling normalisation helpers for Vietnamese text.
/// </summary>
/// <remarks>
/// These helpers use built-in tables instead of ICU, so they give the same answer on every
/// platform, in globalization-invariant mode and under Native AOT.
/// </remarks>
public static class VietnameseNormalizer
{
    private static readonly HashSet<string> Initials = new HashSet<string>(System.StringComparer.Ordinal)
    {
        string.Empty, "b", "c", "ch", "d", "đ", "g", "gh", "gi", "h", "k", "kh", "l", "m", "n", "ng", "ngh",
        "nh", "p", "ph", "qu", "r", "s", "t", "th", "tr", "v", "x",
    };

    private static readonly HashSet<string> Finals = new HashSet<string>(System.StringComparer.Ordinal)
    {
        string.Empty, "c", "ch", "m", "n", "ng", "nh", "p", "t",
    };

    /// <summary>
    /// Composes Vietnamese letters typed with combining marks (NFD input, or the mixed form left by
    /// legacy Windows-1258 software) into precomposed characters, the form expected by most
    /// databases and search indexes. Text that is not Vietnamese is left as it is.
    /// </summary>
    /// <param name="text">The text to compose. <see langword="null"/> is treated as empty.</param>
    /// <returns>The composed text; for Vietnamese letters this equals Unicode NFC.</returns>
    public static string Compose(string? text)
    {
        return string.IsNullOrEmpty(text) ? string.Empty : VnLetters.Compose(text!);
    }

    /// <summary>
    /// Writes every Vietnamese vowel as an ASCII letter followed by combining marks in canonical
    /// order. For Vietnamese letters the result equals Unicode NFD; <c>đ</c> has no decomposition
    /// and other characters are left as they are.
    /// </summary>
    /// <param name="text">The text to decompose. <see langword="null"/> is treated as empty.</param>
    /// <returns>The decomposed text.</returns>
    public static string Decompose(string? text)
    {
        return string.IsNullOrEmpty(text) ? string.Empty : VnLetters.Decompose(text!);
    }

    /// <summary>
    /// Composes the text and moves tone marks to the position required by <paramref name="style"/>,
    /// for example <c>hòa</c> ↔ <c>hoà</c> and <c>thủy</c> ↔ <c>thuỷ</c>. Misplaced marks such as
    /// <c>hòan</c> are corrected to <c>hoàn</c> in both styles.
    /// </summary>
    /// <remarks>
    /// Only words that parse as a single Vietnamese syllable (initial consonant, one to three
    /// vowels, final consonant) and carry exactly one tone mark are changed. Foreign words,
    /// abbreviations and anything ambiguous are kept verbatim. Letter case is preserved.
    /// </remarks>
    /// <param name="text">The text to normalise. <see langword="null"/> is treated as empty.</param>
    /// <param name="style">Old (<see cref="ToneMarkStyle.Traditional"/>) or new (<see cref="ToneMarkStyle.Modern"/>) placement.</param>
    /// <returns>The normalised text.</returns>
    public static string NormalizeToneMarks(string? text, ToneMarkStyle style)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string composed = VnLetters.Compose(text!);
        var sb = new StringBuilder(composed.Length);
        int i = 0;
        while (i < composed.Length)
        {
            if (!char.IsLetter(composed[i]))
            {
                sb.Append(composed[i]);
                i++;
                continue;
            }

            int start = i;
            while (i < composed.Length && char.IsLetter(composed[i]))
            {
                i++;
            }

            sb.Append(PlaceTone(composed.Substring(start, i - start), style));
        }

        return sb.ToString();
    }

    private static string PlaceTone(string word, ToneMarkStyle style)
    {
        int n = word.Length;
        if (n < 2 || n > 8)
        {
            return word;
        }

        var letters = new char[n];
        var rows = new int[n];
        var isVowel = new bool[n];
        var upper = new bool[n];
        int tone = 0;
        int tonePosition = -1;

        for (int k = 0; k < n; k++)
        {
            char c = word[k];
            if (VnLetters.TryGetVowel(c, out int row, out int t, out bool up))
            {
                isVowel[k] = true;
                rows[k] = row;
                upper[k] = up;
                letters[k] = VnLetters.BaseVowels[row];
                if (t > 0)
                {
                    if (tonePosition >= 0)
                    {
                        return word; // two tone marks: not a single syllable we understand
                    }

                    tone = t;
                    tonePosition = k;
                }

                continue;
            }

            char lower = VnLetters.ToLowerChar(c);
            if (!((lower >= 'a' && lower <= 'z') || lower == VnLetters.LowerD))
            {
                return word;
            }

            letters[k] = lower;
        }

        if (tonePosition < 0)
        {
            return word;
        }

        int first = 0;
        while (first < n && !isVowel[first])
        {
            first++;
        }

        // "qu" and "gi" followed by another vowel are initial consonants: quả, giữa.
        if (first > 0 && first + 1 < n && letters[first - 1] == 'q' && letters[first] == 'u' && isVowel[first + 1])
        {
            first++;
        }
        else if (first == 1 && n > 2 && letters[0] == 'g' && letters[1] == 'i' && isVowel[2])
        {
            first = 2;
        }

        int end = first;
        while (end < n && isVowel[end])
        {
            end++;
        }

        for (int k = end; k < n; k++)
        {
            if (isVowel[k])
            {
                return word;
            }
        }

        int vowelCount = end - first;
        string initial = new string(letters, 0, first);
        string final = new string(letters, end, n - end);
        if (vowelCount == 0 || vowelCount > 3 || !Initials.Contains(initial) || !Finals.Contains(final))
        {
            return word;
        }

        int target = TargetVowel(letters, rows, first, end, final.Length > 0, style);
        if (target == tonePosition)
        {
            return word;
        }

        var result = word.ToCharArray();
        for (int k = 0; k < n; k++)
        {
            if (isVowel[k])
            {
                result[k] = VnLetters.Vowel(rows[k], k == target ? tone : 0, upper[k]);
            }
        }

        return new string(result);
    }

    private static int TargetVowel(char[] letters, int[] rows, int first, int end, bool hasFinal, ToneMarkStyle style)
    {
        // A vowel with a breve, circumflex or horn always takes the mark (the last one in ươ).
        int modified = -1;
        for (int k = first; k < end; k++)
        {
            if (VnLetters.IsModifiedRow(rows[k]))
            {
                modified = k;
            }
        }

        if (modified >= 0)
        {
            return modified;
        }

        int count = end - first;
        if (hasFinal)
        {
            return end - 1; // hoàn, thuyết, quýt
        }

        if (count == 1)
        {
            return first;
        }

        if (count == 3)
        {
            return first + 1; // hoài, khuỷu, ngoẹo
        }

        char a = letters[first];
        char b = letters[first + 1];
        bool openGlide = (a == 'o' && (b == 'a' || b == 'e')) || (a == 'u' && b == 'y');
        return style == ToneMarkStyle.Modern && openGlide ? first + 1 : first;
    }
}

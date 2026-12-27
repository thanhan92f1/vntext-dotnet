using System;
using System.Collections;
using System.Collections.Generic;

namespace VnText;

/// <summary>
/// Order of the six tones when two words differ only by their tone marks.
/// </summary>
public enum VietnameseToneOrder
{
    /// <summary>Dictionary order: ngang, huyền, hỏi, ngã, sắc, nặng (a, à, ả, ã, á, ạ).</summary>
    Dictionary,

    /// <summary>Order taught in schools: ngang, sắc, huyền, hỏi, ngã, nặng (a, á, à, ả, ã, ạ).</summary>
    Textbook,
}

/// <summary>
/// Compares strings using the Vietnamese alphabet
/// (a ă â b c d đ e ê g h i k l m n o ô ơ p q r s t u ư v x y, with f j w z in their Latin places).
/// </summary>
/// <remarks>
/// <para>
/// Comparison is done in levels: first the letters without tone marks, then the tone marks
/// (left to right, in the configured <see cref="VietnameseToneOrder"/>), then letter case
/// (lower case first), and finally an ordinal tie-break so that the order is total and stable.
/// Spaces and punctuation sort before digits, digits before letters.
/// </para>
/// <para>
/// NFC and NFD spellings of the same text compare as equal. Digraphs such as <c>ch</c>, <c>ng</c> or
/// <c>nh</c> are treated as two letters, as in modern dictionaries, and digit runs are compared
/// character by character, not numerically.
/// </para>
/// </remarks>
public sealed class VietnameseComparer : IComparer<string?>, IComparer
{
    private const string Alphabet = "aăâbcdđeêfghijklmnoôơpqrstuưvwxyz";
    private const int SeparatorClass = 0;
    private const int DigitClass = 0x10000;
    private const int LetterClass = 0x20000;
    private const int OtherLetterClass = 0x30000;

    private static readonly int[] DictionaryToneRanks = { 0, 1, 4, 2, 3, 5 };
    private static readonly int[] TextbookToneRanks = { 0, 2, 1, 3, 4, 5 };
    private static readonly Dictionary<char, int> LetterRanks = BuildLetterRanks();

    private readonly int[] toneRanks;

    /// <summary>Creates a case-sensitive comparer using <see cref="VietnameseToneOrder.Dictionary"/> tone order.</summary>
    public VietnameseComparer()
        : this(false, VietnameseToneOrder.Dictionary)
    {
    }

    /// <summary>Creates a comparer.</summary>
    /// <param name="ignoreCase">When <see langword="true"/>, strings that differ only in letter case compare as equal.</param>
    /// <param name="toneOrder">The tone order used as secondary key.</param>
    public VietnameseComparer(bool ignoreCase, VietnameseToneOrder toneOrder = VietnameseToneOrder.Dictionary)
    {
        IsCaseInsensitive = ignoreCase;
        ToneOrder = toneOrder;
        toneRanks = toneOrder == VietnameseToneOrder.Textbook ? TextbookToneRanks : DictionaryToneRanks;
    }

    /// <summary>A case-sensitive comparer with dictionary tone order.</summary>
    public static VietnameseComparer Default { get; } = new VietnameseComparer();

    /// <summary>A case-insensitive comparer with dictionary tone order.</summary>
    public static VietnameseComparer IgnoreCase { get; } = new VietnameseComparer(true);

    /// <summary>Whether this comparer ignores letter case.</summary>
    public bool IsCaseInsensitive { get; }

    /// <summary>The tone order used as secondary key.</summary>
    public VietnameseToneOrder ToneOrder { get; }

    /// <inheritdoc />
    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        string a = VnLetters.Compose(x);
        string b = VnLetters.Compose(y);

        int[] primaryA = new int[a.Length];
        int[] primaryB = new int[b.Length];
        int[] toneA = new int[a.Length];
        int[] toneB = new int[b.Length];
        bool[] upperA = new bool[a.Length];
        bool[] upperB = new bool[b.Length];
        Analyze(a, primaryA, toneA, upperA);
        Analyze(b, primaryB, toneB, upperB);

        int common = Math.Min(a.Length, b.Length);
        for (int i = 0; i < common; i++)
        {
            if (primaryA[i] != primaryB[i])
            {
                return primaryA[i] < primaryB[i] ? -1 : 1;
            }
        }

        if (a.Length != b.Length)
        {
            return a.Length < b.Length ? -1 : 1;
        }

        for (int i = 0; i < a.Length; i++)
        {
            int ra = toneRanks[toneA[i]];
            int rb = toneRanks[toneB[i]];
            if (ra != rb)
            {
                return ra < rb ? -1 : 1;
            }
        }

        if (IsCaseInsensitive)
        {
            return Sign(string.CompareOrdinal(VnLetters.ToLower(a), VnLetters.ToLower(b)));
        }

        for (int i = 0; i < a.Length; i++)
        {
            if (upperA[i] != upperB[i])
            {
                return upperA[i] ? 1 : -1;
            }
        }

        return Sign(string.CompareOrdinal(a, b));
    }

    /// <inheritdoc />
    int IComparer.Compare(object? x, object? y)
    {
        if ((x != null && x is not string) || (y != null && y is not string))
        {
            throw new ArgumentException("VietnameseComparer can only compare strings.");
        }

        return Compare(x as string, y as string);
    }

    private static int Sign(int value)
    {
        return value < 0 ? -1 : (value > 0 ? 1 : 0);
    }

    private static Dictionary<char, int> BuildLetterRanks()
    {
        var ranks = new Dictionary<char, int>(Alphabet.Length);
        for (int i = 0; i < Alphabet.Length; i++)
        {
            ranks[Alphabet[i]] = i;
        }

        return ranks;
    }

    private static void Analyze(string s, int[] primary, int[] tone, bool[] upper)
    {
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (VnLetters.TryGetVowel(c, out int row, out int t, out bool up))
            {
                primary[i] = LetterClass + LetterRanks[VnLetters.BaseVowels[row]];
                tone[i] = t;
                upper[i] = up;
                continue;
            }

            char lower = VnLetters.ToLowerChar(c);
            upper[i] = lower != c;
            if (LetterRanks.TryGetValue(lower, out int rank))
            {
                primary[i] = LetterClass + rank;
            }
            else if (c >= '0' && c <= '9')
            {
                primary[i] = DigitClass + (c - '0');
            }
            else if (char.IsLetter(c))
            {
                primary[i] = OtherLetterClass + lower;
            }
            else
            {
                primary[i] = SeparatorClass;
            }
        }
    }
}

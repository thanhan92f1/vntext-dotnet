using System;
using System.Collections.Generic;
using System.Text;

namespace VnText;

/// <summary>Settings for <see cref="VietnameseName.Parse(string?, NameParseOptions?)"/>.</summary>
public sealed class NameParseOptions
{
    /// <summary>
    /// Whether well-known multi-word family names (Âu Dương, Tôn Thất, Tôn Nữ, Công Tằng Tôn Nữ,
    /// Hoàng Phủ, Tư Mã, Gia Cát, Thượng Quan) are kept together. Defaults to <see langword="true"/>.
    /// </summary>
    public bool DetectCompoundFamilyNames { get; set; } = true;

    /// <summary>Extra multi-word family names to recognise, for example <c>"Nguyễn Phúc"</c>.</summary>
    public ICollection<string> AdditionalCompoundFamilyNames { get; } = new List<string>();

    /// <summary>Whether the parts are title-cased ("NGUYỄN văn an" → "Nguyễn Văn An"). Defaults to <see langword="true"/>.</summary>
    public bool TitleCase { get; set; } = true;
}

/// <summary>
/// A Vietnamese personal name split into family name (họ), middle name (tên đệm) and given name (tên).
/// </summary>
/// <remarks>
/// Vietnamese names are written family name first and given name last. The split is purely
/// positional: the first word (or a known compound family name) is the family name, the last word
/// is the given name, and everything between is the middle name. Names written in Western order,
/// or given names of more than one word, cannot be detected automatically.
/// </remarks>
public sealed class VietnameseName
{
    private static readonly string[] BuiltInCompounds =
    {
        "công tằng tôn nữ", "âu dương", "tôn thất", "tôn nữ", "hoàng phủ", "tư mã", "gia cát", "thượng quan",
    };

    private VietnameseName(string familyName, string middleName, string givenName)
    {
        FamilyName = familyName;
        MiddleName = middleName;
        GivenName = givenName;
    }

    /// <summary>Family name (họ), for example "Nguyễn" or "Âu Dương". Empty when the input had a single word.</summary>
    public string FamilyName { get; }

    /// <summary>Middle name (tên đệm), possibly several words or empty.</summary>
    public string MiddleName { get; }

    /// <summary>Given name (tên), the word people are addressed by and sorted on.</summary>
    public string GivenName { get; }

    /// <summary>The full name with single spaces, family name first.</summary>
    public string FullName
    {
        get
        {
            var parts = new List<string>(3);
            if (FamilyName.Length > 0)
            {
                parts.Add(FamilyName);
            }

            if (MiddleName.Length > 0)
            {
                parts.Add(MiddleName);
            }

            if (GivenName.Length > 0)
            {
                parts.Add(GivenName);
            }

            return string.Join(" ", parts);
        }
    }

    /// <summary>
    /// Splits a full name. Whitespace is collapsed and NFD input is composed first.
    /// </summary>
    /// <param name="fullName">The name, family name first. <see langword="null"/> is treated as empty.</param>
    /// <param name="options">Optional settings.</param>
    /// <returns>The parsed name; all parts are empty when the input is blank.</returns>
    /// <example><c>Parse("nguyễn  thị minh KHAI")</c> gives family "Nguyễn", middle "Thị Minh", given "Khai".</example>
    public static VietnameseName Parse(string? fullName, NameParseOptions? options = null)
    {
        NameParseOptions o = options ?? new NameParseOptions();
        List<string> words = SplitWords(fullName);
        if (o.TitleCase)
        {
            for (int i = 0; i < words.Count; i++)
            {
                words[i] = TitleCaseWord(words[i]);
            }
        }

        if (words.Count == 0)
        {
            return new VietnameseName(string.Empty, string.Empty, string.Empty);
        }

        if (words.Count == 1)
        {
            return new VietnameseName(string.Empty, string.Empty, words[0]);
        }

        int familyWords = o.DetectCompoundFamilyNames ? CompoundLength(words, o) : 1;
        string family = string.Join(" ", words.GetRange(0, familyWords));
        string middle = string.Join(" ", words.GetRange(familyWords, words.Count - familyWords - 1));
        return new VietnameseName(family, middle, words[words.Count - 1]);
    }

    /// <summary>
    /// Title-cases a name: each word starts with a capital letter and the rest is lower case,
    /// including Vietnamese letters and đ. Letters after a hyphen or apostrophe are capitalised too
    /// (for example "H'Hen Niê"). Whitespace is collapsed.
    /// </summary>
    /// <param name="name">The name. <see langword="null"/> is treated as empty.</param>
    /// <returns>The title-cased name.</returns>
    public static string ToTitleCase(string? name)
    {
        List<string> words = SplitWords(name);
        for (int i = 0; i < words.Count; i++)
        {
            words[i] = TitleCaseWord(words[i]);
        }

        return string.Join(" ", words);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return FullName;
    }

    private static List<string> SplitWords(string? text)
    {
        var words = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            return words;
        }

        string composed = VnLetters.Compose(text!);
        var current = new StringBuilder();
        foreach (char c in composed)
        {
            if (char.IsWhiteSpace(c))
            {
                if (current.Length > 0)
                {
                    words.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
        {
            words.Add(current.ToString());
        }

        return words;
    }

    private static string TitleCaseWord(string word)
    {
        var chars = word.ToCharArray();
        bool capitalizeNext = true;
        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];
            if (char.IsLetter(c))
            {
                chars[i] = capitalizeNext ? VnLetters.ToUpperChar(c) : VnLetters.ToLowerChar(c);
                capitalizeNext = false;
            }
            else
            {
                capitalizeNext = c == '-' || c == '\'' || c == '\u2019';
            }
        }

        return new string(chars);
    }

    private static int CompoundLength(List<string> words, NameParseOptions o)
    {
        int best = 1;
        foreach (string compound in BuiltInCompounds)
        {
            best = Math.Max(best, MatchCompound(words, compound));
        }

        foreach (string compound in o.AdditionalCompoundFamilyNames)
        {
            if (!string.IsNullOrEmpty(compound))
            {
                best = Math.Max(best, MatchCompound(words, VnLetters.ToLower(VnLetters.Compose(compound))));
            }
        }

        return best;
    }

    /// <returns>Number of words in <paramref name="lowerCompound"/> when the name starts with it and still has a given name after it; otherwise 0.</returns>
    private static int MatchCompound(List<string> words, string lowerCompound)
    {
        List<string> parts = SplitWords(lowerCompound);
        if (parts.Count < 2 || parts.Count >= words.Count)
        {
            return 0;
        }

        for (int i = 0; i < parts.Count; i++)
        {
            if (!string.Equals(VnLetters.ToLower(words[i]), parts[i], StringComparison.Ordinal))
            {
                return 0;
            }
        }

        return parts.Count;
    }
}

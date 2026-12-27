using System;
using System.Globalization;
using System.Text;

namespace VnText;

/// <summary>
/// ASCII folding and slug generation for Vietnamese text.
/// </summary>
public static class VietnameseText
{
    /// <summary>
    /// Removes Vietnamese tone marks and vowel modifiers and replaces <c>đ</c>/<c>Đ</c> with
    /// <c>d</c>/<c>D</c>, which Unicode decomposition alone does not do.
    /// </summary>
    /// <remarks>
    /// Input may be precomposed (NFC), decomposed (NFD) or a mix of both. Letters from other
    /// Latin alphabets (for example <c>ñ</c> or <c>ç</c>) are folded through Unicode
    /// decomposition when the runtime supports it. Everything else is returned unchanged.
    /// </remarks>
    /// <param name="text">The text to fold. <see langword="null"/> is treated as empty.</param>
    /// <returns>The folded text.</returns>
    /// <example><c>RemoveDiacritics("Đường Lê Lợi")</c> returns <c>"Duong Le Loi"</c>.</example>
    public static string RemoveDiacritics(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string composed = VnLetters.Compose(text!);
        var sb = new StringBuilder(composed.Length);
        foreach (char c in composed)
        {
            if (c < 0x80)
            {
                sb.Append(c);
            }
            else if (VnLetters.TryGetVowel(c, out int row, out _, out bool upper))
            {
                sb.Append(VnLetters.AsciiBase(row, upper));
            }
            else if (c == VnLetters.LowerD)
            {
                sb.Append('d');
            }
            else if (c == VnLetters.UpperD)
            {
                sb.Append('D');
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                // A stray combining mark that did not attach to a Vietnamese vowel.
                continue;
            }
            else
            {
                AppendFolded(sb, c);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Turns arbitrary text into a URL slug: diacritics are removed, letters are lower-cased and
    /// every run of characters other than ASCII letters and digits becomes one separator.
    /// </summary>
    /// <param name="text">The text to convert. <see langword="null"/> is treated as empty.</param>
    /// <param name="options">Optional settings; defaults to <c>-</c> as separator, lower case, no length limit.</param>
    /// <returns>The slug, possibly empty.</returns>
    /// <example><c>ToSlug("Cộng hoà Xã hội Chủ nghĩa Việt Nam")</c> returns <c>"cong-hoa-xa-hoi-chu-nghia-viet-nam"</c>.</example>
    public static string ToSlug(string? text, SlugOptions? options = null)
    {
        SlugOptions o = options ?? new SlugOptions();
        string separator = o.Separator ?? string.Empty;
        string folded = RemoveDiacritics(text);
        var sb = new StringBuilder(folded.Length);
        bool pendingSeparator = false;
        foreach (char original in folded)
        {
            char c = original;
            bool keep = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
            if (c >= 'A' && c <= 'Z')
            {
                keep = true;
                if (o.Lowercase)
                {
                    c = (char)(c + 32);
                }
            }

            if (!keep)
            {
                pendingSeparator = sb.Length > 0;
                continue;
            }

            if (pendingSeparator)
            {
                sb.Append(separator);
                pendingSeparator = false;
            }

            sb.Append(c);
        }

        string slug = sb.ToString();
        if (o.MaxLength > 0 && slug.Length > o.MaxLength)
        {
            slug = Truncate(slug, o.MaxLength, separator);
        }

        return slug;
    }

    private static string Truncate(string slug, int maxLength, string separator)
    {
        if (separator.Length > 0)
        {
            // Prefer cutting at a word boundary so the slug does not end with half a word.
            for (int i = maxLength; i > 0; i--)
            {
                if (i + separator.Length <= slug.Length
                    && string.CompareOrdinal(slug, i, separator, 0, separator.Length) == 0)
                {
                    return slug.Substring(0, i);
                }
            }
        }

        return slug.Substring(0, maxLength);
    }

    private static void AppendFolded(StringBuilder sb, char c)
    {
        if (char.IsSurrogate(c) || !char.IsLetter(c))
        {
            sb.Append(c);
            return;
        }

        string decomposed;
        try
        {
            decomposed = new string(c, 1).Normalize(NormalizationForm.FormD);
        }
        catch (PlatformNotSupportedException)
        {
            // Globalization-invariant runtimes may not ship normalization data.
            sb.Append(c);
            return;
        }
        catch (ArgumentException)
        {
            sb.Append(c);
            return;
        }

        foreach (char d in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(d) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(d);
            }
        }
    }
}

/// <summary>
/// Settings for <see cref="VietnameseText.ToSlug(string?, SlugOptions?)"/>.
/// </summary>
public sealed class SlugOptions
{
    /// <summary>Text placed between words. Defaults to <c>-</c>. An empty string joins words directly.</summary>
    public string Separator { get; set; } = "-";

    /// <summary>
    /// Maximum slug length in characters; 0 (the default) means unlimited. Longer slugs are cut at the
    /// last separator that fits, or hard-cut when the first word alone is too long.
    /// </summary>
    public int MaxLength { get; set; }

    /// <summary>Whether ASCII letters are lower-cased. Defaults to <see langword="true"/>.</summary>
    public bool Lowercase { get; set; } = true;
}

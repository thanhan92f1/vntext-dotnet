using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace VnText;

/// <summary>Mobile network that a number prefix was originally allocated to.</summary>
public enum MobileCarrier
{
    /// <summary>Not a known mobile prefix.</summary>
    Unknown,

    /// <summary>Viettel: 032–039, 086, 095, 096, 097, 098.</summary>
    Viettel,

    /// <summary>VinaPhone: 081–085, 088, 091, 094.</summary>
    Vinaphone,

    /// <summary>MobiFone: 070, 076–079, 089, 090, 093.</summary>
    MobiFone,

    /// <summary>Vietnamobile: 052, 056, 058, 092.</summary>
    Vietnamobile,

    /// <summary>Gmobile: 059, 099.</summary>
    Gmobile,

    /// <summary>iTel (Indochina Telecom): 087.</summary>
    Itel,

    /// <summary>Wintel (previously Reddi): 055.</summary>
    Wintel,
}

/// <summary>A mobile number accepted by <see cref="VietnamesePhone.TryParse(string?, out PhoneNumberInfo?, bool)"/>.</summary>
public sealed class PhoneNumberInfo
{
    internal PhoneNumberInfo(string nationalNumber, MobileCarrier carrier, bool convertedFromLegacy)
    {
        NationalNumber = nationalNumber;
        Carrier = carrier;
        ConvertedFromLegacy = convertedFromLegacy;
    }

    /// <summary>The 10-digit national form, for example <c>0912345678</c>.</summary>
    public string NationalNumber { get; }

    /// <summary>The E.164 form, for example <c>+84912345678</c>.</summary>
    public string E164 => "+84" + NationalNumber.Substring(1);

    /// <summary>
    /// The network the prefix was allocated to. Since mobile number portability started in 2018 a
    /// subscriber may have moved to another network, so treat this as a hint.
    /// </summary>
    public MobileCarrier Carrier { get; }

    /// <summary>Whether the input was an old 11-digit number that was mapped to its 10-digit form.</summary>
    public bool ConvertedFromLegacy { get; }

    /// <inheritdoc />
    public override string ToString()
    {
        return NationalNumber;
    }
}

/// <summary>
/// Validation and normalisation of Vietnamese mobile phone numbers (10 digits, +84 country code).
/// </summary>
/// <remarks>
/// Accepts national (<c>0912 345 678</c>) and international (<c>+84 912 345 678</c>, <c>84912345678</c>,
/// <c>0084912345678</c>) forms with spaces, dots, dashes and parentheses. Optionally maps the 11-digit
/// numbers that were converted to 10 digits in 2018 (for example 0120 → 070). Prefix allocations change
/// over time; the table reflects the allocations known when this version was released.
/// </remarks>
public static class VietnamesePhone
{
    // Mobile prefixes and operators: English Wikipedia, "Telephone numbers in Vietnam", mobile table
    // (https://en.wikipedia.org/wiki/Telephone_numbers_in_Vietnam), checked 2026-12-28.
    private static readonly Dictionary<string, MobileCarrier> Prefixes = BuildPrefixes();

    // 2018 conversion of 11-digit numbers (15/9/2018–30/6/2019, Bộ TT&TT): VietnamNet, "Bảng tổng hợp
    // đổi 11 số thành 10 số các nhà mạng" (https://vietnamnet.vn/bang-tong-hop-doi-11-so-thanh-10-so-cac-nha-mang-i375066.html),
    // checked 2026-12-28; all 21 rows match.

    private static readonly Dictionary<string, string> LegacyPrefixes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // MobiFone
        ["0120"] = "070",
        ["0121"] = "079",
        ["0122"] = "077",
        ["0126"] = "076",
        ["0128"] = "078",

        // VinaPhone
        ["0123"] = "083",
        ["0124"] = "084",
        ["0125"] = "085",
        ["0127"] = "081",
        ["0129"] = "082",

        // Viettel
        ["0162"] = "032",
        ["0163"] = "033",
        ["0164"] = "034",
        ["0165"] = "035",
        ["0166"] = "036",
        ["0167"] = "037",
        ["0168"] = "038",
        ["0169"] = "039",

        // Vietnamobile
        ["0186"] = "056",
        ["0188"] = "058",

        // Gmobile
        ["0199"] = "059",
    };

    /// <summary>Returns whether the input is a Vietnamese mobile number.</summary>
    /// <param name="input">The number in national or international form.</param>
    /// <param name="convertLegacyPrefixes">Whether old 11-digit numbers (01xx) are accepted and converted.</param>
    /// <returns><see langword="true"/> when valid.</returns>
    public static bool IsValidMobile(string? input, bool convertLegacyPrefixes = false)
    {
        return TryParse(input, out _, convertLegacyPrefixes);
    }

    /// <summary>Returns the 10-digit national form (<c>0912345678</c>) or <see langword="null"/> when invalid.</summary>
    /// <param name="input">The number in national or international form.</param>
    /// <param name="convertLegacyPrefixes">Whether old 11-digit numbers (01xx) are accepted and converted.</param>
    /// <returns>The national number or <see langword="null"/>.</returns>
    public static string? ToNational(string? input, bool convertLegacyPrefixes = false)
    {
        return TryParse(input, out PhoneNumberInfo? info, convertLegacyPrefixes) ? info.NationalNumber : null;
    }

    /// <summary>Returns the E.164 form (<c>+84912345678</c>) or <see langword="null"/> when invalid.</summary>
    /// <param name="input">The number in national or international form.</param>
    /// <param name="convertLegacyPrefixes">Whether old 11-digit numbers (01xx) are accepted and converted.</param>
    /// <returns>The E.164 number or <see langword="null"/>.</returns>
    public static string? ToE164(string? input, bool convertLegacyPrefixes = false)
    {
        return TryParse(input, out PhoneNumberInfo? info, convertLegacyPrefixes) ? info.E164 : null;
    }

    /// <summary>Parses and validates a Vietnamese mobile number.</summary>
    /// <param name="input">The number in national or international form.</param>
    /// <param name="info">The normalised number when the method returns <see langword="true"/>.</param>
    /// <param name="convertLegacyPrefixes">Whether old 11-digit numbers (01xx) are accepted and converted.</param>
    /// <returns><see langword="true"/> when valid.</returns>
    public static bool TryParse(string? input, [NotNullWhen(true)] out PhoneNumberInfo? info, bool convertLegacyPrefixes = false)
    {
        info = null;
        if (input == null)
        {
            return false;
        }

        var sb = new StringBuilder(input.Length);
        bool plus = false;
        foreach (char c in input)
        {
            if (c >= '0' && c <= '9')
            {
                sb.Append(c);
            }
            else if (c == '+' && sb.Length == 0 && !plus)
            {
                plus = true;
            }
            else if (!(c == ' ' || c == '.' || c == '-' || c == '(' || c == ')' || c == '\t'))
            {
                return false;
            }
        }

        string digits = sb.ToString();
        if (plus)
        {
            if (!digits.StartsWith("84", StringComparison.Ordinal))
            {
                return false;
            }

            digits = Trunk(digits.Substring(2));
        }
        else if (digits.StartsWith("0084", StringComparison.Ordinal))
        {
            digits = Trunk(digits.Substring(4));
        }
        else if (digits.StartsWith("84", StringComparison.Ordinal) && digits.Length >= 11 && digits.Length <= 12)
        {
            digits = Trunk(digits.Substring(2));
        }

        bool legacy = false;
        if (convertLegacyPrefixes && digits.Length == 11
            && LegacyPrefixes.TryGetValue(digits.Substring(0, 4), out string? modern))
        {
            digits = modern + digits.Substring(4);
            legacy = true;
        }

        if (digits.Length != 10 || !Prefixes.TryGetValue(digits.Substring(0, 3), out MobileCarrier carrier))
        {
            return false;
        }

        info = new PhoneNumberInfo(digits, carrier, legacy);
        return true;
    }

    internal static IReadOnlyDictionary<string, MobileCarrier> PrefixTable => Prefixes;

    internal static IReadOnlyDictionary<string, string> LegacyPrefixTable => LegacyPrefixes;

    /// <summary>Re-adds the national trunk prefix 0, tolerating "+84 0912…" written with a redundant 0.</summary>
    private static string Trunk(string subscriber)
    {
        return subscriber.Length > 0 && subscriber[0] == '0' ? subscriber : "0" + subscriber;
    }

    private static Dictionary<string, MobileCarrier> BuildPrefixes()
    {
        var map = new Dictionary<string, MobileCarrier>(StringComparer.Ordinal);
        Add(map, MobileCarrier.Viettel, "032 033 034 035 036 037 038 039 086 095 096 097 098");
        Add(map, MobileCarrier.Vinaphone, "081 082 083 084 085 088 091 094");
        Add(map, MobileCarrier.MobiFone, "070 076 077 078 079 089 090 093");
        Add(map, MobileCarrier.Vietnamobile, "052 056 058 092");
        Add(map, MobileCarrier.Gmobile, "059 099");
        Add(map, MobileCarrier.Itel, "087");
        Add(map, MobileCarrier.Wintel, "055");
        return map;
    }

    /// <param name="map">Target map.</param>
    /// <param name="carrier">Carrier for every prefix in the list.</param>
    /// <param name="prefixes">Space-separated three-digit prefixes.</param>
    private static void Add(Dictionary<string, MobileCarrier> map, MobileCarrier carrier, string prefixes)
    {
        for (int i = 0; i + 3 <= prefixes.Length; i += 4)
        {
            map[prefixes.Substring(i, 3)] = carrier;
        }
    }
}

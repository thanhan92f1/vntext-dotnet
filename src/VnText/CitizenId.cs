using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace VnText;

/// <summary>Sex encoded in the fourth digit of a citizen ID.</summary>
public enum Gender
{
    /// <summary>Male (even fourth digit).</summary>
    Male,

    /// <summary>Female (odd fourth digit).</summary>
    Female,
}

/// <summary>Fields decoded from a 12-digit citizen ID (số định danh cá nhân / CCCD).</summary>
public sealed class CitizenIdInfo
{
    internal CitizenIdInfo(string value, string provinceCode, string provinceName, Gender gender, int birthYear)
    {
        Value = value;
        ProvinceCode = provinceCode;
        ProvinceName = provinceName;
        Gender = gender;
        BirthYear = birthYear;
    }

    /// <summary>The 12 digits.</summary>
    public string Value { get; }

    /// <summary>The 3-digit code of the province where the birth was registered, for example "001".</summary>
    public string ProvinceCode { get; }

    /// <summary>The province name for <see cref="ProvinceCode"/> (one of the 63 provinces in use when the codes were assigned).</summary>
    public string ProvinceName { get; }

    /// <summary>Sex encoded in the fourth digit.</summary>
    public Gender Gender { get; }

    /// <summary>Year of birth from the century code and digits 5–6.</summary>
    public int BirthYear { get; }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value;
    }
}

/// <summary>
/// Structural validation of the 12-digit Vietnamese personal identification number printed on
/// citizen identity cards (căn cước công dân).
/// </summary>
/// <remarks>
/// <para>
/// Layout: digits 1–3 are the province code of birth registration, digit 4 encodes sex and century
/// (0/1 = male/female born 1900–1999, 2/3 = 2000–2099, 4/5 = 2100–2199, 6/7 = 2200–2299, 8/9 = 2300–2399),
/// digits 5–6 are the last two digits of the birth year and digits 7–12 are a serial number.
/// </para>
/// <para>
/// There is no check digit, so a number that passes is merely well-formed; it may never have been
/// issued. The province codes are those assigned for the 63 provinces; they stay valid for numbers
/// issued before later administrative mergers.
/// </para>
/// </remarks>
public static class CitizenId
{
    // Province codes (Phụ lục I, Thông tư 07/2016/TT-BCA, carried over by Thông tư 59/2021/TT-BCA) and
    // the century/sex rule (Điều 7, Thông tư 07/2016/TT-BCA), as republished by the Government portal
    // (https://xaydungchinhsach.chinhphu.vn/cach-nho-12-so-can-cuoc-cong-dan-gan-chip-cuc-de-119220914161814354.htm)
    // and Báo Quốc tế (https://baoquocte.vn/tra-cuu-ma-63-tinh-thanh-tren-the-can-cuoc-cong-dan-232141.html),
    // checked 2026-12-28. All 63 rows match Báo Quốc tế; the Government page lists Bắc Giang as 023,
    // which contradicts Báo Quốc tế and Wikipedia (024), so 024 is kept.
    private static readonly Dictionary<string, string> Provinces = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["001"] = "Hà Nội",
        ["002"] = "Hà Giang",
        ["004"] = "Cao Bằng",
        ["006"] = "Bắc Kạn",
        ["008"] = "Tuyên Quang",
        ["010"] = "Lào Cai",
        ["011"] = "Điện Biên",
        ["012"] = "Lai Châu",
        ["014"] = "Sơn La",
        ["015"] = "Yên Bái",
        ["017"] = "Hòa Bình",
        ["019"] = "Thái Nguyên",
        ["020"] = "Lạng Sơn",
        ["022"] = "Quảng Ninh",
        ["024"] = "Bắc Giang",
        ["025"] = "Phú Thọ",
        ["026"] = "Vĩnh Phúc",
        ["027"] = "Bắc Ninh",
        ["030"] = "Hải Dương",
        ["031"] = "Hải Phòng",
        ["033"] = "Hưng Yên",
        ["034"] = "Thái Bình",
        ["035"] = "Hà Nam",
        ["036"] = "Nam Định",
        ["037"] = "Ninh Bình",
        ["038"] = "Thanh Hóa",
        ["040"] = "Nghệ An",
        ["042"] = "Hà Tĩnh",
        ["044"] = "Quảng Bình",
        ["045"] = "Quảng Trị",
        ["046"] = "Thừa Thiên Huế",
        ["048"] = "Đà Nẵng",
        ["049"] = "Quảng Nam",
        ["051"] = "Quảng Ngãi",
        ["052"] = "Bình Định",
        ["054"] = "Phú Yên",
        ["056"] = "Khánh Hòa",
        ["058"] = "Ninh Thuận",
        ["060"] = "Bình Thuận",
        ["062"] = "Kon Tum",
        ["064"] = "Gia Lai",
        ["066"] = "Đắk Lắk",
        ["067"] = "Đắk Nông",
        ["068"] = "Lâm Đồng",
        ["070"] = "Bình Phước",
        ["072"] = "Tây Ninh",
        ["074"] = "Bình Dương",
        ["075"] = "Đồng Nai",
        ["077"] = "Bà Rịa - Vũng Tàu",
        ["079"] = "Hồ Chí Minh",
        ["080"] = "Long An",
        ["082"] = "Tiền Giang",
        ["083"] = "Bến Tre",
        ["084"] = "Trà Vinh",
        ["086"] = "Vĩnh Long",
        ["087"] = "Đồng Tháp",
        ["089"] = "An Giang",
        ["091"] = "Kiên Giang",
        ["092"] = "Cần Thơ",
        ["093"] = "Hậu Giang",
        ["094"] = "Sóc Trăng",
        ["095"] = "Bạc Liêu",
        ["096"] = "Cà Mau",
    };

    /// <summary>Number of province codes known to this library.</summary>
    public static int ProvinceCount => Provinces.Count;

    internal static IReadOnlyDictionary<string, string> ProvinceTable => Provinces;

    /// <summary>Returns the province name for a 3-digit code such as <c>"079"</c>, or <see langword="null"/> when unknown.</summary>
    /// <param name="code">The province code.</param>
    /// <returns>The name or <see langword="null"/>.</returns>
    public static string? GetProvinceName(string? code)
    {
        return code != null && Provinces.TryGetValue(code, out string? name) ? name : null;
    }

    /// <summary>Returns whether <paramref name="value"/> is a well-formed 12-digit citizen ID.</summary>
    /// <param name="value">The ID; surrounding and inner spaces are ignored.</param>
    /// <param name="asOf">Reference date for the "not born in the future" check; defaults to today.</param>
    /// <returns><see langword="true"/> when the structure is valid.</returns>
    public static bool IsValid(string? value, DateTime? asOf = null)
    {
        return TryParse(value, out _, asOf);
    }

    /// <summary>Parses a 12-digit citizen ID and decodes its fields.</summary>
    /// <param name="value">The ID; spaces are ignored.</param>
    /// <param name="info">The decoded fields when the method returns <see langword="true"/>.</param>
    /// <param name="asOf">Reference date for the "not born in the future" check; defaults to today.</param>
    /// <returns><see langword="true"/> when the structure is valid.</returns>
    public static bool TryParse(string? value, [NotNullWhen(true)] out CitizenIdInfo? info, DateTime? asOf = null)
    {
        info = null;
        if (value == null)
        {
            return false;
        }

        var chars = new List<char>(12);
        foreach (char c in value)
        {
            if (!char.IsWhiteSpace(c))
            {
                chars.Add(c);
            }
        }

        string s = new string(chars.ToArray());
        if (s.Length != 12 || !TaxCode.AllDigits(s))
        {
            return false;
        }

        string province = s.Substring(0, 3);
        if (!Provinces.TryGetValue(province, out string? provinceName))
        {
            return false;
        }

        int code = s[3] - '0';
        int birthYear = 1900 + (code / 2 * 100) + ((s[4] - '0') * 10) + (s[5] - '0');
        int currentYear = (asOf ?? DateTime.Today).Year;
        if (birthYear > currentYear)
        {
            return false;
        }

        info = new CitizenIdInfo(s, province, provinceName, code % 2 == 0 ? Gender.Male : Gender.Female, birthYear);
        return true;
    }
}

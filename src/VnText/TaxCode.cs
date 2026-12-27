using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace VnText;

/// <summary>A tax code (mã số thuế, MST) that passed <see cref="TaxCode.TryParse(string?, out TaxCodeInfo?)"/>.</summary>
public sealed class TaxCodeInfo
{
    internal TaxCodeInfo(string baseCode, string? branchSuffix)
    {
        BaseCode = baseCode;
        BranchSuffix = branchSuffix;
    }

    /// <summary>The 10-digit code of the taxpayer (or of the parent unit for a branch).</summary>
    public string BaseCode { get; }

    /// <summary>The 3-digit dependent-unit suffix (001–999) of a 13-digit code, or <see langword="null"/>.</summary>
    public string? BranchSuffix { get; }

    /// <summary>Whether this is a 13-digit code of a branch or other dependent unit.</summary>
    public bool IsBranch => BranchSuffix != null;

    /// <summary>The code in its canonical written form: <c>0123456789</c> or <c>0123456789-001</c>.</summary>
    public string Value => BranchSuffix == null ? BaseCode : BaseCode + "-" + BranchSuffix;

    /// <inheritdoc />
    public override string ToString()
    {
        return Value;
    }
}

/// <summary>
/// Validation of Vietnamese tax codes (mã số thuế): 10 digits with a mod-11 check digit, optionally
/// followed by a 3-digit suffix for branches and other dependent units.
/// </summary>
/// <remarks>
/// The check digit is the tenth digit, N10 = 10 − (31·N1 + 29·N2 + 23·N3 + 19·N4 + 17·N5 + 13·N6 + 7·N7 + 5·N8 + 3·N9) mod 11.
/// A remainder of 0 would need a check digit of 10; this library treats such codes as invalid (no public
/// source found covers that case). Formula as described by https://chogia.vn/ma-so-thue/cong-cu/kiem-tra-mst,
/// checked 2026-12-28.
/// This is a structural check only: it does not tell whether the code was ever issued or is still active.
/// </remarks>
public static class TaxCode
{
    private static readonly int[] Weights = { 31, 29, 23, 19, 17, 13, 7, 5, 3 };

    /// <summary>Computes the check digit for the first nine digits of a tax code.</summary>
    /// <param name="firstNineDigits">Exactly nine ASCII digits.</param>
    /// <returns>The check digit 0–9, or -1 when the input is not nine digits or no check digit exists.</returns>
    public static int ComputeCheckDigit(string? firstNineDigits)
    {
        if (firstNineDigits == null || firstNineDigits.Length != 9 || !AllDigits(firstNineDigits))
        {
            return -1;
        }

        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            sum += (firstNineDigits[i] - '0') * Weights[i];
        }

        int check = 10 - (sum % 11);
        return check == 10 ? -1 : check;
    }

    /// <summary>Returns whether <paramref name="value"/> is a structurally valid 10- or 13-digit tax code.</summary>
    /// <param name="value">The code; spaces are ignored and the branch suffix may be written with or without a dash.</param>
    /// <returns><see langword="true"/> when valid.</returns>
    public static bool IsValid(string? value)
    {
        return TryParse(value, out _);
    }

    /// <summary>Parses and validates a tax code.</summary>
    /// <param name="value">The code, for example <c>0123456789</c>, <c>0123456789-001</c> or <c>0123456789001</c>.</param>
    /// <param name="info">The parsed code when the method returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the code is valid.</returns>
    public static bool TryParse(string? value, [NotNullWhen(true)] out TaxCodeInfo? info)
    {
        info = null;
        if (value == null)
        {
            return false;
        }

        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (!char.IsWhiteSpace(c))
            {
                sb.Append(c);
            }
        }

        string s = sb.ToString();
        string baseCode;
        string? branch = null;
        if (s.Length == 10)
        {
            baseCode = s;
        }
        else if (s.Length == 13)
        {
            baseCode = s.Substring(0, 10);
            branch = s.Substring(10);
        }
        else if (s.Length == 14 && s[10] == '-')
        {
            baseCode = s.Substring(0, 10);
            branch = s.Substring(11);
        }
        else
        {
            return false;
        }

        if (!AllDigits(baseCode) || (branch != null && (!AllDigits(branch) || branch == "000")))
        {
            return false;
        }

        if (ComputeCheckDigit(baseCode.Substring(0, 9)) != baseCode[9] - '0')
        {
            return false;
        }

        info = new TaxCodeInfo(baseCode, branch);
        return true;
    }

    internal static bool AllDigits(string s)
    {
        foreach (char c in s)
        {
            if (c < '0' || c > '9')
            {
                return false;
            }
        }

        return true;
    }
}

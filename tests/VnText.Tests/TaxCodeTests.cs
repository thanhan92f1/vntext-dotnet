using Xunit;

namespace VnText.Tests;

public class TaxCodeTests
{
    [Theory]
    [InlineData("123456789", 3)]
    [InlineData("030000000", 0)]
    [InlineData("111111111", 6)]
    [InlineData("400000000", 7)]
    [InlineData("987654321", -1)]
    [InlineData("000000000", -1)]
    [InlineData("12345678", -1)]
    [InlineData("12345678x", -1)]
    [InlineData("1234567890", -1)]
    public void ComputesCheckDigits(string firstNine, int expected)
    {
        Assert.Equal(expected, TaxCode.ComputeCheckDigit(firstNine));
    }

    [Theory]
    [InlineData("1234567893")]
    [InlineData("0300000000")]
    [InlineData("1111111116")]
    [InlineData("5555555551")]
    [InlineData("2468135795")]
    [InlineData("1234567893-001")]
    [InlineData("1234567893001")]
    [InlineData("1234567893-999")]
    [InlineData(" 1234 567 893 ")]
    public void AcceptsValidCodes(string code)
    {
        Assert.True(TaxCode.IsValid(code));
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("9876543210")]
    [InlineData("0000000000")]
    [InlineData("123456789")]
    [InlineData("12345678931")]
    [InlineData("1234567893-000")]
    [InlineData("1234567893-01")]
    [InlineData("1234567893_001")]
    [InlineData("12345678a3")]
    [InlineData("")]
    public void RejectsInvalidCodes(string code)
    {
        Assert.False(TaxCode.IsValid(code));
    }

    [Fact]
    public void RejectsNull()
    {
        Assert.False(TaxCode.IsValid(null));
        Assert.Equal(-1, TaxCode.ComputeCheckDigit(null));
    }

    [Fact]
    public void ParsesBranchCodes()
    {
        Assert.True(TaxCode.TryParse("1234567893001", out TaxCodeInfo? info));
        Assert.True(info.IsBranch);
        Assert.Equal("1234567893", info.BaseCode);
        Assert.Equal("001", info.BranchSuffix);
        Assert.Equal("1234567893-001", info.Value);
        Assert.Equal("1234567893-001", info.ToString());
    }

    [Fact]
    public void ParsesTenDigitCodes()
    {
        Assert.True(TaxCode.TryParse("0300000000", out TaxCodeInfo? info));
        Assert.False(info.IsBranch);
        Assert.Null(info.BranchSuffix);
        Assert.Equal("0300000000", info.Value);
    }

    [Fact]
    public void EveryComputedCheckDigitValidates()
    {
        for (int i = 0; i < 2000; i++)
        {
            string firstNine = (i * 499_979L % 1_000_000_000L).ToString("D9", System.Globalization.CultureInfo.InvariantCulture);
            int check = TaxCode.ComputeCheckDigit(firstNine);
            for (int d = 0; d <= 9; d++)
            {
                Assert.Equal(d == check, TaxCode.IsValid(firstNine + (char)('0' + d)));
            }
        }
    }
}

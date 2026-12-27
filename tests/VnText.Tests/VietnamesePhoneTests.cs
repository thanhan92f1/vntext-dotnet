using Xunit;

namespace VnText.Tests;

public class VietnamesePhoneTests
{
    [Theory]
    [InlineData("0912345678", "0912345678")]
    [InlineData("0912 345 678", "0912345678")]
    [InlineData("0912.345.678", "0912345678")]
    [InlineData("(091) 234-5678", "0912345678")]
    [InlineData("+84 912 345 678", "0912345678")]
    [InlineData("+84912345678", "0912345678")]
    [InlineData("+84 0912 345 678", "0912345678")]
    [InlineData("84912345678", "0912345678")]
    [InlineData("0084912345678", "0912345678")]
    [InlineData("0381234567", "0381234567")]
    [InlineData("0871234567", "0871234567")]
    public void NormalisesValidNumbers(string input, string expected)
    {
        Assert.Equal(expected, VietnamesePhone.ToNational(input));
        Assert.True(VietnamesePhone.IsValidMobile(input));
    }

    [Theory]
    [InlineData("0912345678", "+84912345678")]
    [InlineData("+84 97 123 4567", "+84971234567")]
    public void FormatsAsE164(string input, string expected)
    {
        Assert.Equal(expected, VietnamesePhone.ToE164(input));
    }

    [Theory]
    [InlineData("091234567")] // 9 digits
    [InlineData("09123456789")] // 11 digits
    [InlineData("0112345678")] // unallocated prefix
    [InlineData("0241234567")] // landline area code prefix
    [InlineData("+1 202 555 0100")]
    [InlineData("+84 912 abc 678")]
    [InlineData("09+12345678")]
    [InlineData("01201234567")] // legacy, not converted by default
    [InlineData("")]
    public void RejectsInvalidNumbers(string input)
    {
        Assert.False(VietnamesePhone.IsValidMobile(input));
        Assert.Null(VietnamesePhone.ToE164(input));
    }

    [Fact]
    public void RejectsNull()
    {
        Assert.False(VietnamesePhone.IsValidMobile(null));
        Assert.Null(VietnamesePhone.ToNational(null));
    }

    [Theory]
    [InlineData("0981234567", MobileCarrier.Viettel)]
    [InlineData("0321234567", MobileCarrier.Viettel)]
    [InlineData("0911234567", MobileCarrier.Vinaphone)]
    [InlineData("0831234567", MobileCarrier.Vinaphone)]
    [InlineData("0901234567", MobileCarrier.MobiFone)]
    [InlineData("0891234567", MobileCarrier.MobiFone)]
    [InlineData("0921234567", MobileCarrier.Vietnamobile)]
    [InlineData("0991234567", MobileCarrier.Gmobile)]
    [InlineData("0871234567", MobileCarrier.Itel)]
    [InlineData("0551234567", MobileCarrier.Wintel)]
    [InlineData("0521234567", MobileCarrier.Vietnamobile)]
    [InlineData("0951234567", MobileCarrier.Viettel)]
    public void ReportsTheAllocatedCarrier(string input, MobileCarrier carrier)
    {
        Assert.True(VietnamesePhone.TryParse(input, out PhoneNumberInfo? info));
        Assert.Equal(carrier, info.Carrier);
        Assert.False(info.ConvertedFromLegacy);
    }

    [Theory]
    [InlineData("01201234567", "0701234567", MobileCarrier.MobiFone)]
    [InlineData("0127 123 4567", "0811234567", MobileCarrier.Vinaphone)]
    [InlineData("+84 169 123 4567", "0391234567", MobileCarrier.Viettel)]
    [InlineData("841861234567", "0561234567", MobileCarrier.Vietnamobile)]
    [InlineData("01991234567", "0591234567", MobileCarrier.Gmobile)]
    public void ConvertsLegacyElevenDigitNumbersWhenAsked(string input, string expected, MobileCarrier carrier)
    {
        Assert.True(VietnamesePhone.TryParse(input, out PhoneNumberInfo? info, convertLegacyPrefixes: true));
        Assert.Equal(expected, info.NationalNumber);
        Assert.Equal(carrier, info.Carrier);
        Assert.True(info.ConvertedFromLegacy);
        Assert.Equal("+84" + expected.Substring(1), info.E164);
        Assert.Equal(expected, info.ToString());
    }

    [Fact]
    public void LegacyConversionDoesNotAcceptUnknownElevenDigitPrefixes()
    {
        Assert.False(VietnamesePhone.IsValidMobile("01111234567", convertLegacyPrefixes: true));
    }
}

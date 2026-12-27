using Xunit;

namespace VnText.Tests;

public class NumberToWordsTests
{
    [Theory]
    [InlineData(0L, "không")]
    [InlineData(1L, "một")]
    [InlineData(5L, "năm")]
    [InlineData(10L, "mười")]
    [InlineData(11L, "mười một")]
    [InlineData(14L, "mười bốn")]
    [InlineData(15L, "mười lăm")]
    [InlineData(20L, "hai mươi")]
    [InlineData(21L, "hai mươi mốt")]
    [InlineData(24L, "hai mươi tư")]
    [InlineData(25L, "hai mươi lăm")]
    [InlineData(55L, "năm mươi lăm")]
    [InlineData(99L, "chín mươi chín")]
    [InlineData(100L, "một trăm")]
    [InlineData(101L, "một trăm linh một")]
    [InlineData(104L, "một trăm linh bốn")]
    [InlineData(105L, "một trăm linh năm")]
    [InlineData(110L, "một trăm mười")]
    [InlineData(111L, "một trăm mười một")]
    [InlineData(115L, "một trăm mười lăm")]
    [InlineData(121L, "một trăm hai mươi mốt")]
    [InlineData(999L, "chín trăm chín mươi chín")]
    [InlineData(1_000L, "một nghìn")]
    [InlineData(1_001L, "một nghìn không trăm linh một")]
    [InlineData(1_010L, "một nghìn không trăm mười")]
    [InlineData(1_100L, "một nghìn một trăm")]
    [InlineData(10_000L, "mười nghìn")]
    [InlineData(21_000L, "hai mươi mốt nghìn")]
    [InlineData(105_000L, "một trăm linh năm nghìn")]
    [InlineData(1_000_000L, "một triệu")]
    [InlineData(1_000_005L, "một triệu không trăm linh năm")]
    [InlineData(1_005_000L, "một triệu không trăm linh năm nghìn")]
    [InlineData(2_500_000L, "hai triệu năm trăm nghìn")]
    [InlineData(1_000_000_000L, "một tỷ")]
    [InlineData(1_000_000_005L, "một tỷ không trăm linh năm")]
    [InlineData(1_000_050_000L, "một tỷ không trăm năm mươi nghìn")]
    [InlineData(1_000_000_000_000L, "một nghìn tỷ")]
    [InlineData(5_003_000_000_000L, "năm nghìn không trăm linh ba tỷ")]
    [InlineData(-15L, "âm mười lăm")]
    [InlineData(-1_000_000_000L, "âm một tỷ")]
    public void ConvertsIntegers(long number, string expected)
    {
        Assert.Equal(expected, NumberToWords.Convert(number));
    }

    [Fact]
    public void ConvertsLongMinValue()
    {
        Assert.Equal(
            "âm chín tỷ hai trăm hai mươi ba triệu ba trăm bảy mươi hai nghìn không trăm ba mươi sáu tỷ "
            + "tám trăm năm mươi tư triệu bảy trăm bảy mươi lăm nghìn tám trăm linh tám",
            NumberToWords.Convert(long.MinValue));
    }

    [Fact]
    public void ConvertsULongMaxValue()
    {
        Assert.Equal(
            "mười tám tỷ bốn trăm bốn mươi sáu triệu bảy trăm bốn mươi tư nghìn không trăm bảy mươi ba tỷ "
            + "bảy trăm linh chín triệu năm trăm năm mươi mốt nghìn sáu trăm mười lăm",
            NumberToWords.Convert(ulong.MaxValue));
    }

    [Fact]
    public void SupportsSouthernDialectWords()
    {
        var options = new NumberWordsOptions { ZeroTens = ZeroTensWord.Le, Thousand = ThousandWord.Ngan };
        Assert.Equal("một trăm lẻ năm ngàn", NumberToWords.Convert(105_000, options));
        Assert.Equal("hai ngàn không trăm lẻ một", NumberToWords.Convert(2_001, options));
    }

    [Fact]
    public void CanReadFourAsBon()
    {
        var options = new NumberWordsOptions { UseTuForFour = false };
        Assert.Equal("hai mươi bốn", NumberToWords.Convert(24, options));
        Assert.Equal("mười bốn", NumberToWords.Convert(14, options));
    }

    [Theory]
    [InlineData(0L, "không đồng")]
    [InlineData(105_000L, "một trăm linh năm nghìn đồng")]
    [InlineData(1_250_000L, "một triệu hai trăm năm mươi nghìn đồng")]
    [InlineData(-50_000L, "âm năm mươi nghìn đồng")]
    public void ConvertsVndAmounts(long amount, string expected)
    {
        Assert.Equal(expected, NumberToWords.ConvertVnd(amount));
    }

    [Fact]
    public void CapitalisesForInvoices()
    {
        var options = new NumberWordsOptions { Capitalize = true, ZeroTens = ZeroTensWord.Le };
        Assert.Equal("Một trăm lẻ năm nghìn đồng", NumberToWords.ConvertVnd(105_000, options));
        Assert.Equal("Âm mười", NumberToWords.Convert(-10, options));
        Assert.Equal("Không", NumberToWords.Convert(0UL, options));
    }
}

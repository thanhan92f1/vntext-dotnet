using System;
using Xunit;

namespace VnText.Tests;

public class CitizenIdTests
{
    private static readonly DateTime AsOf = new DateTime(2026, 6, 1);

    [Theory]
    [InlineData("001099012345", "001", "Hà Nội", Gender.Male, 1999)]
    [InlineData("079301000001", "079", "Hồ Chí Minh", Gender.Female, 2001)]
    [InlineData("048185123456", "048", "Đà Nẵng", Gender.Female, 1985)]
    [InlineData("096226999999", "096", "Cà Mau", Gender.Male, 2026)]
    [InlineData("031 300 000 000", "031", "Hải Phòng", Gender.Female, 2000)]
    public void DecodesValidIds(string id, string province, string provinceName, Gender gender, int year)
    {
        Assert.True(CitizenId.TryParse(id, out CitizenIdInfo? info, AsOf));
        Assert.Equal(province, info.ProvinceCode);
        Assert.Equal(provinceName, info.ProvinceName);
        Assert.Equal(gender, info.Gender);
        Assert.Equal(year, info.BirthYear);
        Assert.Equal(id.Replace(" ", string.Empty, StringComparison.Ordinal), info.Value);
        Assert.Equal(info.Value, info.ToString());
    }

    [Theory]
    [InlineData("003099012345")] // 003 is not a province code
    [InlineData("100099012345")]
    [InlineData("00109901234")] // 11 digits
    [InlineData("0010990123456")] // 13 digits
    [InlineData("00109901234a")]
    [InlineData("001227000000")] // born 2027, after the reference date
    [InlineData("001400000000")] // born 2100
    [InlineData("")]
    public void RejectsMalformedIds(string id)
    {
        Assert.False(CitizenId.IsValid(id, AsOf));
    }

    [Fact]
    public void RejectsNull()
    {
        Assert.False(CitizenId.IsValid(null));
    }

    [Fact]
    public void DefaultsToTodayForTheFutureCheck()
    {
        Assert.True(CitizenId.IsValid("001099012345"));
        Assert.False(CitizenId.IsValid("001899012345")); // born 2399
    }

    [Fact]
    public void KnowsSixtyThreeProvinces()
    {
        Assert.Equal(63, CitizenId.ProvinceCount);
        Assert.Equal("Cần Thơ", CitizenId.GetProvinceName("092"));
        Assert.Null(CitizenId.GetProvinceName("999"));
        Assert.Null(CitizenId.GetProvinceName(null));
    }
}

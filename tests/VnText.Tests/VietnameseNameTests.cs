using Xunit;

namespace VnText.Tests;

public class VietnameseNameTests
{
    [Theory]
    [InlineData("Nguyễn Văn An", "Nguyễn", "Văn", "An")]
    [InlineData("  nguyễn   thị minh KHAI ", "Nguyễn", "Thị Minh", "Khai")]
    [InlineData("Lê Hà", "Lê", "", "Hà")]
    [InlineData("Hà", "", "", "Hà")]
    [InlineData("Âu Dương Phong", "Âu Dương", "", "Phong")]
    [InlineData("tôn thất thuyết", "Tôn Thất", "", "Thuyết")]
    [InlineData("Công Tằng Tôn Nữ Thị Hà", "Công Tằng Tôn Nữ", "Thị", "Hà")]
    [InlineData("Âu Dương", "Âu", "", "Dương")]
    [InlineData("ĐẶNG THÙY TRÂM", "Đặng", "Thùy", "Trâm")]
    public void SplitsNames(string input, string family, string middle, string given)
    {
        VietnameseName name = VietnameseName.Parse(input);
        Assert.Equal(family, name.FamilyName);
        Assert.Equal(middle, name.MiddleName);
        Assert.Equal(given, name.GivenName);
    }

    [Fact]
    public void FullNameJoinsPartsWithSingleSpaces()
    {
        VietnameseName name = VietnameseName.Parse(" trần   hưng   đạo ");
        Assert.Equal("Trần Hưng Đạo", name.FullName);
        Assert.Equal("Trần Hưng Đạo", name.ToString());
    }

    [Fact]
    public void BlankInputGivesEmptyParts()
    {
        VietnameseName name = VietnameseName.Parse("   ");
        Assert.Equal(string.Empty, name.FullName);
        Assert.Equal(string.Empty, VietnameseName.Parse(null).GivenName);
    }

    [Fact]
    public void CompoundDetectionCanBeDisabledOrExtended()
    {
        var off = new NameParseOptions { DetectCompoundFamilyNames = false };
        Assert.Equal("Âu", VietnameseName.Parse("Âu Dương Phong", off).FamilyName);

        var extended = new NameParseOptions();
        extended.AdditionalCompoundFamilyNames.Add("nguyễn phúc");
        VietnameseName royal = VietnameseName.Parse("Nguyễn Phúc Vĩnh San", extended);
        Assert.Equal("Nguyễn Phúc", royal.FamilyName);
        Assert.Equal("Vĩnh", royal.MiddleName);
        Assert.Equal("San", royal.GivenName);
    }

    [Fact]
    public void TitleCaseCanBeTurnedOff()
    {
        var options = new NameParseOptions { TitleCase = false };
        Assert.Equal("nguyễn", VietnameseName.Parse("nguyễn văn an", options).FamilyName);
    }

    [Theory]
    [InlineData("NGUYỄN văn AN", "Nguyễn Văn An")]
    [InlineData("đỗ  đức   ĐẠT", "Đỗ Đức Đạt")]
    [InlineData("h'hen niê", "H'Hen Niê")]
    [InlineData("lê-văn", "Lê-Văn")]
    [InlineData("ư", "Ư")]
    [InlineData("", "")]
    public void TitleCasesNames(string input, string expected)
    {
        Assert.Equal(expected, VietnameseName.ToTitleCase(input));
    }

    [Fact]
    public void TitleCaseComposesDecomposedInput()
    {
        Assert.Equal("Việt", VietnameseName.ToTitleCase("vie\u0323\u0302t"));
    }
}

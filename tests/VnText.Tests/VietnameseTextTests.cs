using Xunit;

namespace VnText.Tests;

public class VietnameseTextTests
{
    [Theory]
    [InlineData("Tiếng Việt", "Tieng Viet")]
    [InlineData("Đường Lê Lợi", "Duong Le Loi")]
    [InlineData("đĐ", "dD")]
    [InlineData("Cộng hoà xã hội chủ nghĩa", "Cong hoa xa hoi chu nghia")]
    [InlineData("ẮẰẲẴẶ ấầẩẫậ Ơ ư", "AAAAA aaaaa O u")]
    [InlineData("Nguyễn Thị Minh Khai 123!", "Nguyen Thi Minh Khai 123!")]
    [InlineData("plain ascii", "plain ascii")]
    [InlineData("", "")]
    public void RemoveDiacriticsFoldsVietnamese(string input, string expected)
    {
        Assert.Equal(expected, VietnameseText.RemoveDiacritics(input));
    }

    [Fact]
    public void RemoveDiacriticsHandlesDecomposedInput()
    {
        string nfd = "Tie\u0302\u0301ng Vie\u0323\u0302t";
        Assert.Equal("Tieng Viet", VietnameseText.RemoveDiacritics(nfd));
    }

    [Fact]
    public void RemoveDiacriticsDropsStrayMarksAndFoldsOtherLatinLetters()
    {
        Assert.Equal("x", VietnameseText.RemoveDiacritics("x\u0301"));
        Assert.Equal("Cafe Nandu", VietnameseText.RemoveDiacritics("Café Ñandú"));
    }

    [Fact]
    public void RemoveDiacriticsTreatsNullAsEmpty()
    {
        Assert.Equal(string.Empty, VietnameseText.RemoveDiacritics(null));
    }

    [Fact]
    public void RemoveDiacriticsFoldsEveryVietnameseLetterToAscii()
    {
        foreach (char c in TestData.AllVowels + "đĐ")
        {
            string folded = VietnameseText.RemoveDiacritics(new string(c, 1));
            Assert.Single(folded);
            Assert.InRange(folded[0], 'A', 'z');
        }
    }

    [Theory]
    [InlineData("Cộng hoà Xã hội Chủ nghĩa Việt Nam", "cong-hoa-xa-hoi-chu-nghia-viet-nam")]
    [InlineData("  Đà Nẵng -- 2026!! ", "da-nang-2026")]
    [InlineData("Phở bò & bánh mì", "pho-bo-banh-mi")]
    [InlineData("???", "")]
    [InlineData("Hello_World", "hello-world")]
    public void ToSlugBuildsUrlSlugs(string input, string expected)
    {
        Assert.Equal(expected, VietnameseText.ToSlug(input));
    }

    [Fact]
    public void ToSlugHonoursOptions()
    {
        var options = new SlugOptions { Separator = "_", Lowercase = false };
        Assert.Equal("Tieng_Viet", VietnameseText.ToSlug("Tiếng Việt", options));
        Assert.Equal("tiengviet", VietnameseText.ToSlug("Tiếng Việt", new SlugOptions { Separator = string.Empty }));
    }

    [Theory]
    [InlineData(10, "ha-noi-mua")]
    [InlineData(6, "ha-noi")]
    [InlineData(7, "ha-noi")]
    [InlineData(2, "ha")]
    [InlineData(1, "h")]
    public void ToSlugTruncatesAtWordBoundaries(int maxLength, string expected)
    {
        string slug = VietnameseText.ToSlug("Hà Nội mùa thu", new SlugOptions { MaxLength = maxLength });
        Assert.Equal(expected, slug);
    }

    [Fact]
    public void ToSlugHardCutsASingleLongWord()
    {
        Assert.Equal("nghieng", VietnameseText.ToSlug("nghiêngngả", new SlugOptions { MaxLength = 7 }));
    }
}

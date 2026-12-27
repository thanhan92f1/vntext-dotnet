using System.Text;
using Xunit;

namespace VnText.Tests;

public class VietnameseNormalizerTests
{
    [Fact]
    public void ComposeMatchesUnicodeNfcForEveryLetter()
    {
        foreach (char c in TestData.AllVowels)
        {
            string nfd = new string(c, 1).Normalize(NormalizationForm.FormD);
            Assert.Equal(new string(c, 1), VietnameseNormalizer.Compose(nfd));
        }
    }

    [Fact]
    public void DecomposeMatchesUnicodeNfdForEveryLetter()
    {
        foreach (char c in TestData.AllVowels)
        {
            string expected = new string(c, 1).Normalize(NormalizationForm.FormD);
            Assert.Equal(expected, VietnameseNormalizer.Decompose(new string(c, 1)));
        }
    }

    [Theory]
    [InlineData("Tie\u0302\u0301ng Vie\u0323\u0302t", "Tiếng Việt")]
    [InlineData("Vie\u0302\u0323t", "Việt")]
    [InlineData("tie\u0301\u0302ng", "tiếng")]
    [InlineData("\u00EA\u0301", "ế")]
    [InlineData("u\u031B\u0323", "ự")]
    [InlineData("a\u0340 a\u0341", "à á")]
    [InlineData("đi\u0300", "đì")]
    [InlineData("no marks", "no marks")]
    public void ComposeHandlesDecomposedAndMixedInput(string input, string expected)
    {
        Assert.Equal(expected, VietnameseNormalizer.Compose(input));
    }

    [Fact]
    public void ComposeKeepsMarksItCannotAttach()
    {
        // A second tone mark has nowhere to go and must not be lost.
        Assert.Equal("á\u0300", VietnameseNormalizer.Compose("a\u0301\u0300"));
        Assert.Equal("x\u0301", VietnameseNormalizer.Compose("x\u0301"));
    }

    [Fact]
    public void DecomposeRoundTripsThroughCompose()
    {
        const string text = "Người Việt Nam yêu hoà bình, Đà Nẵng, khuỷu tay.";
        string nfd = VietnameseNormalizer.Decompose(text);
        Assert.Equal(text.Normalize(NormalizationForm.FormD), nfd);
        Assert.Equal(text, VietnameseNormalizer.Compose(nfd));
    }

    [Fact]
    public void NullAndEmptyAreEmpty()
    {
        Assert.Equal(string.Empty, VietnameseNormalizer.Compose(null));
        Assert.Equal(string.Empty, VietnameseNormalizer.Decompose(null));
        Assert.Equal(string.Empty, VietnameseNormalizer.NormalizeToneMarks(null, ToneMarkStyle.Modern));
    }

    [Theory]
    [InlineData("hòa", "hoà")]
    [InlineData("Hòa Bình", "Hoà Bình")]
    [InlineData("HÒA", "HOÀ")]
    [InlineData("khỏe", "khoẻ")]
    [InlineData("thủy", "thuỷ")]
    [InlineData("Thủy", "Thuỷ")]
    [InlineData("ủy ban", "uỷ ban")]
    [InlineData("hóa đơn", "hoá đơn")]
    [InlineData("hòan", "hoàn")]
    [InlineData("hoàn", "hoàn")]
    [InlineData("quý", "quý")]
    [InlineData("quả", "quả")]
    [InlineData("qúa", "quá")]
    [InlineData("của", "của")]
    [InlineData("giữa", "giữa")]
    [InlineData("gía", "giá")]
    [InlineData("gì", "gì")]
    [InlineData("người", "người")]
    [InlineData("nghĩa", "nghĩa")]
    [InlineData("hoài", "hoài")]
    [InlineData("khuỷu", "khuỷu")]
    [InlineData("huỳnh", "huỳnh")]
    [InlineData("tuần", "tuần")]
    [InlineData("rượu", "rượu")]
    [InlineData("thuở", "thuở")]
    [InlineData("mùa", "mùa")]
    public void ModernStylePutsTheMarkOnTheMainVowel(string input, string expected)
    {
        Assert.Equal(expected, VietnameseNormalizer.NormalizeToneMarks(input, ToneMarkStyle.Modern));
    }

    [Theory]
    [InlineData("hoà", "hòa")]
    [InlineData("Hoà Bình", "Hòa Bình")]
    [InlineData("khoẻ", "khỏe")]
    [InlineData("thuỷ", "thủy")]
    [InlineData("THUỶ", "THỦY")]
    [InlineData("uỷ ban", "ủy ban")]
    [InlineData("hoàn", "hoàn")]
    [InlineData("hòan", "hoàn")]
    [InlineData("quý", "quý")]
    [InlineData("thuyền", "thuyền")]
    [InlineData("hoài", "hoài")]
    public void TraditionalStylePutsTheMarkOnTheFirstVowelOfOpenGlides(string input, string expected)
    {
        Assert.Equal(expected, VietnameseNormalizer.NormalizeToneMarks(input, ToneMarkStyle.Traditional));
    }

    [Theory]
    [InlineData("café")]
    [InlineData("naïve")]
    [InlineData("hòax")]
    [InlineData("xyzá")]
    [InlineData("hòá")]
    [InlineData("à")]
    public void WordsThatAreNotVietnameseSyllablesAreKept(string word)
    {
        Assert.Equal(word, VietnameseNormalizer.NormalizeToneMarks(word, ToneMarkStyle.Modern));
    }

    [Fact]
    public void ToneNormalisationAcceptsDecomposedInputAndKeepsPunctuation()
    {
        string input = "Ho\u0300a Bi\u0300nh, thu\u0309y!";
        Assert.Equal("Hoà Bình, thuỷ!", VietnameseNormalizer.NormalizeToneMarks(input, ToneMarkStyle.Modern));
        Assert.Equal("Hòa Bình, thủy!", VietnameseNormalizer.NormalizeToneMarks(input, ToneMarkStyle.Traditional));
    }
}

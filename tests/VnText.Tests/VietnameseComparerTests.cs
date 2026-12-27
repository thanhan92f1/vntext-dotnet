using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Xunit;

namespace VnText.Tests;

public class VietnameseComparerTests
{
    private static string[] Sorted(IComparer<string?> comparer, params string[] items)
    {
        var copy = items.ToArray();
        Array.Sort(copy, comparer);
        return copy;
    }

    [Fact]
    public void SortsByVietnameseAlphabet()
    {
        string[] result = Sorted(VietnameseComparer.Default, "e", "đ", "d", "b", "â", "ă", "a", "ê", "ơ", "ô", "o", "ư", "u", "y", "x");
        Assert.Equal(new[] { "a", "ă", "â", "b", "d", "đ", "e", "ê", "o", "ô", "ơ", "u", "ư", "x", "y" }, result);
    }

    [Fact]
    public void PlacesDBeforeE()
    {
        // Ordinal comparison would put Đ (U+0110) after every ASCII letter.
        Assert.True(string.CompareOrdinal("Đạt", "Em") > 0);
        Assert.True(VietnameseComparer.Default.Compare("Đạt", "Em") < 0);
        Assert.True(VietnameseComparer.Default.Compare("Dũng", "Đạt") < 0);
    }

    [Fact]
    public void SortsGivenNames()
    {
        string[] result = Sorted(VietnameseComparer.Default, "Đạt", "Dũng", "Ân", "Anh", "Ăn", "Yến", "Bảo");
        Assert.Equal(new[] { "Anh", "Ăn", "Ân", "Bảo", "Dũng", "Đạt", "Yến" }, result);
    }

    [Fact]
    public void UsesDictionaryToneOrderByDefault()
    {
        string[] result = Sorted(VietnameseComparer.Default, "bạ", "bá", "bã", "bả", "bà", "ba");
        Assert.Equal(new[] { "ba", "bà", "bả", "bã", "bá", "bạ" }, result);
    }

    [Fact]
    public void SupportsTextbookToneOrder()
    {
        var comparer = new VietnameseComparer(false, VietnameseToneOrder.Textbook);
        string[] result = Sorted(comparer, "bạ", "bá", "bã", "bả", "bà", "ba");
        Assert.Equal(new[] { "ba", "bá", "bà", "bả", "bã", "bạ" }, result);
        Assert.Equal(VietnameseToneOrder.Textbook, comparer.ToneOrder);
    }

    [Fact]
    public void LettersOutrankTones()
    {
        // "bà" < "bác" because the base letters "ba" are a prefix of "bac".
        Assert.True(VietnameseComparer.Default.Compare("bà", "bác") < 0);
        Assert.True(VietnameseComparer.Default.Compare("bạc", "bai") < 0);
        Assert.True(VietnameseComparer.Default.Compare("ba bà", "bà ba") < 0);
    }

    [Fact]
    public void SeparatorsSortBeforeDigitsAndDigitsBeforeLetters()
    {
        string[] result = Sorted(VietnameseComparer.Default, "ab", "a1", "a b", "a");
        Assert.Equal(new[] { "a", "a b", "a1", "ab" }, result);
    }

    [Fact]
    public void LowerCaseSortsFirstWhenCaseSensitive()
    {
        Assert.True(VietnameseComparer.Default.Compare("an", "An") < 0);
        Assert.True(VietnameseComparer.Default.Compare("An", "ăn") < 0);
        Assert.False(VietnameseComparer.Default.IsCaseInsensitive);
    }

    [Fact]
    public void IgnoreCaseTreatsCaseVariantsAsEqual()
    {
        Assert.Equal(0, VietnameseComparer.IgnoreCase.Compare("ĐẶNG", "đặng"));
        Assert.Equal(0, VietnameseComparer.IgnoreCase.Compare("Việt Nam", "VIỆT NAM"));
        Assert.NotEqual(0, VietnameseComparer.IgnoreCase.Compare("a-b", "a b"));
        Assert.True(VietnameseComparer.IgnoreCase.IsCaseInsensitive);
    }

    [Fact]
    public void NfcAndNfdCompareEqual()
    {
        const string nfc = "Hoà Bình";
        string nfd = nfc.Normalize(NormalizationForm.FormD);
        Assert.Equal(0, VietnameseComparer.Default.Compare(nfc, nfd));
    }

    [Fact]
    public void NullsSortFirst()
    {
        Assert.Equal(0, VietnameseComparer.Default.Compare(null, null));
        Assert.True(VietnameseComparer.Default.Compare(null, "a") < 0);
        Assert.True(VietnameseComparer.Default.Compare("a", null) > 0);
    }

    [Fact]
    public void IsAntisymmetricAndConsistentOnASample()
    {
        string[] words = { "Ánh", "anh", "Anh", "ảnh", "ăn", "ẵm", "đá", "da", "Đà", "dạ", "x", "1", " ", "Zô", "Ô", "ơ", "ư", "u" };
        foreach (string a in words)
        {
            foreach (string b in words)
            {
                int ab = VietnameseComparer.Default.Compare(a, b);
                int ba = VietnameseComparer.Default.Compare(b, a);
                Assert.Equal(-ab, ba);
                Assert.Equal(a == b, ab == 0);
            }
        }
    }

    [Fact]
    public void NonGenericInterfaceComparesStringsAndRejectsOtherTypes()
    {
        IComparer comparer = VietnameseComparer.Default;
        Assert.True(comparer.Compare("a", "b") < 0);
        Assert.Throws<ArgumentException>(() => comparer.Compare("a", 1));
    }

    [Fact]
    public void WorksWithLinqOrderBy()
    {
        var names = new List<string> { "Trinh", "Thu", "Tâm", "Tú", "Từ" };
        var ordered = names.OrderBy(n => n, VietnameseComparer.Default).ToList();
        Assert.Equal(new[] { "Tâm", "Thu", "Trinh", "Tú", "Từ" }, ordered);
    }
}

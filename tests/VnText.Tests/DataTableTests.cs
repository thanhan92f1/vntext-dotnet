using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace VnText.Tests;

/// <summary>Consistency checks for the built-in reference tables.</summary>
public class DataTableTests
{
    [Fact]
    public void ProvinceCodesAreThreeDigitsInRangeAndNamesAreUnique()
    {
        IReadOnlyDictionary<string, string> table = CitizenId.ProvinceTable;
        Assert.Equal(63, table.Count);
        foreach (KeyValuePair<string, string> row in table)
        {
            Assert.Equal(3, row.Key.Length);
            Assert.True(row.Key.All(c => c >= '0' && c <= '9'), row.Key);
            int code = int.Parse(row.Key, System.Globalization.CultureInfo.InvariantCulture);
            Assert.InRange(code, 1, 96);
            Assert.False(string.IsNullOrWhiteSpace(row.Value));
        }

        Assert.Equal(table.Count, table.Values.Distinct().Count());
    }

    [Theory]
    [InlineData("001", "Hà Nội")]
    [InlineData("024", "Bắc Giang")]
    [InlineData("046", "Thừa Thiên Huế")]
    [InlineData("077", "Bà Rịa - Vũng Tàu")]
    [InlineData("079", "Hồ Chí Minh")]
    [InlineData("096", "Cà Mau")]
    public void ProvinceSpotChecksMatchThePublishedTable(string code, string name)
    {
        Assert.Equal(name, CitizenId.GetProvinceName(code));
    }

    [Fact]
    public void ProvinceCodesSkipTheUnassignedNumbers()
    {
        // Codes that do not appear in the published table (gaps between provinces).
        foreach (string code in new[] { "000", "003", "005", "023", "028", "029", "032", "039", "041", "097" })
        {
            Assert.Null(CitizenId.GetProvinceName(code));
        }
    }

    [Fact]
    public void MobilePrefixesAreThreeDigitsStartingWithZeroAndHaveACarrier()
    {
        IReadOnlyDictionary<string, MobileCarrier> table = VietnamesePhone.PrefixTable;
        Assert.Equal(37, table.Count);
        foreach (KeyValuePair<string, MobileCarrier> row in table)
        {
            Assert.Equal(3, row.Key.Length);
            Assert.Equal('0', row.Key[0]);
            Assert.True(row.Key.All(c => c >= '0' && c <= '9'), row.Key);
            Assert.NotEqual(MobileCarrier.Unknown, row.Value);
        }
    }

    [Fact]
    public void EveryCarrierHasAtLeastOnePrefix()
    {
        IReadOnlyDictionary<string, MobileCarrier> table = VietnamesePhone.PrefixTable;
        foreach (MobileCarrier carrier in new[]
        {
            MobileCarrier.Viettel, MobileCarrier.Vinaphone, MobileCarrier.MobiFone, MobileCarrier.Vietnamobile,
            MobileCarrier.Gmobile, MobileCarrier.Itel, MobileCarrier.Wintel,
        })
        {
            Assert.Contains(carrier, table.Values);
        }
    }

    [Fact]
    public void LegacyPrefixesMapToCurrentPrefixesOfTheSameCarrier()
    {
        IReadOnlyDictionary<string, string> legacy = VietnamesePhone.LegacyPrefixTable;
        IReadOnlyDictionary<string, MobileCarrier> current = VietnamesePhone.PrefixTable;
        Assert.Equal(21, legacy.Count);
        Assert.Equal(legacy.Count, legacy.Values.Distinct().Count());
        foreach (KeyValuePair<string, string> row in legacy)
        {
            Assert.Equal(4, row.Key.Length);
            Assert.StartsWith("01", row.Key, System.StringComparison.Ordinal);
            Assert.Contains(row.Value, current);
        }

        Assert.Equal(MobileCarrier.MobiFone, current[legacy["0120"]]);
        Assert.Equal(MobileCarrier.Vinaphone, current[legacy["0123"]]);
        Assert.Equal(MobileCarrier.Viettel, current[legacy["0162"]]);
        Assert.Equal(MobileCarrier.Vietnamobile, current[legacy["0188"]]);
        Assert.Equal(MobileCarrier.Gmobile, current[legacy["0199"]]);
    }
}

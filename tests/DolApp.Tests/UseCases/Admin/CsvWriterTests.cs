using System.Globalization;
using DolApp.Application.UseCases.Admin.Export;

namespace DolApp.Tests.UseCases.Admin;

/// Dışa aktarmanın CSV biçimi (C10): başlık, tırnaklama, dizi, boolean, zaman, tarih, sayı ve boş değer.

public class CsvWriterTests
{
    [Fact]
    public void ToString_WritesHeaderAndRowsWithNewline()
    {
        var csvWriter = new CsvWriter("id", "value");
        csvWriter.WriteRow(1L, "kural");
        csvWriter.WriteRow(2L, "ogrenen");

        Assert.Equal("id,value\n1,kural\n2,ogrenen\n", csvWriter.ToString());
    }

    [Fact]
    public void WriteRow_ArrayIsPostgresFormat_AndQuotedBecauseOfComma()
    {
        var csvWriter = new CsvWriter("rule_outfit", "accessories", "final_outfit");
        csvWriter.WriteRow(new List<long> { 18, 26, 36 }, new List<long>(), null);

        Assert.Equal("rule_outfit,accessories,final_outfit\n\"{18,26,36}\",{},\n", csvWriter.ToString());
    }

    [Fact]
    public void WriteRow_SingleItemArray_IsNotQuoted()
    {
        var csvWriter = new CsvWriter("accessories");
        csvWriter.WriteRow(new List<long> { 40 });

        Assert.Equal("accessories\n{40}\n", csvWriter.ToString());
    }

    [Fact]
    public void WriteRow_TextWithCommaQuoteOrNewline_IsQuotedAndQuotesDoubled()
    {
        var csvWriter = new CsvWriter("old_value", "new_value", "plain");
        csvWriter.WriteRow("a,b", "say \"hi\"\nnext", "#1A2B3C");

        Assert.Equal("old_value,new_value,plain\n\"a,b\",\"say \"\"hi\"\"\nnext\",#1A2B3C\n", csvWriter.ToString());
    }

    [Fact]
    public void Format_BooleanAndNull()
    {
        Assert.Equal("true", CsvWriter.Format(true));
        Assert.Equal("false", CsvWriter.Format(false));
        Assert.Equal(string.Empty, CsvWriter.Format(null));
    }

    [Fact]
    public void Format_DateTimeIsIsoUtcWithSixDecimals()
    {
        var utc = new DateTime(2026, 12, 5, 14, 22, 0, DateTimeKind.Utc).AddTicks(1234567);
        var unspecified = new DateTime(2026, 12, 5, 14, 22, 0, DateTimeKind.Unspecified);
        var offset = new DateTimeOffset(2026, 12, 5, 17, 22, 0, TimeSpan.FromHours(3));

        Assert.Equal("2026-12-05T14:22:00.123456Z", CsvWriter.Format(utc));
        Assert.Equal("2026-12-05T14:22:00.000000Z", CsvWriter.Format(unspecified));
        Assert.Equal("2026-12-05T14:22:00.000000Z", CsvWriter.Format(offset));
    }

    [Fact]
    public void Format_DateOnly()
    {
        Assert.Equal("2026-12-06", CsvWriter.Format(new DateOnly(2026, 12, 6)));
    }

    [Fact]
    public void Format_NumbersAreCultureInvariant_EvenInTurkishCulture()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.Equal("9.4", CsvWriter.Format(9.4m));
            Assert.Equal("-2.8", CsvWriter.Format(-2.8m));
            Assert.Equal("0.873", CsvWriter.Format(0.873m));
            Assert.Equal("1234567", CsvWriter.Format(1234567L));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }
}
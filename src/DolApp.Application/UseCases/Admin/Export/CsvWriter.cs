using System.Collections;
using System.Globalization;
using System.Text;

namespace DolApp.Application.UseCases.Admin.Export;

/// Dışa aktarmanın CSV biçimi (C10; 4. Hafta Planı, Z11 "CSV kuralları"). Veritabanına gitmez; birim testiyle denenir.
///   - UTF-8 (BOM'suz; zip'e yazan taraf kodlar), virgülle ayrılmış, satır sonu \n, ilk satır başlık.
///   - Virgül, çift tırnak ya da satır sonu içeren alan çift tırnağa alınır; içindeki tırnak ikilenir ("{1,2,3}").
///   - Diziler PostgreSQL biçiminde: {1,2,3}; boş dizi {}. Boolean: true / false.
///   - Zaman ISO 8601, UTC, 6 ondalık: 2026-12-05T14:22:00.000000Z. Tarih: 2026-12-06.
///   - Sayılar kültürden bağımsız (Türkçe ortamda 9,4 değil 9.4). Boş değer (null) boş hücre.
/// Ömer'in okuyucusu (ml, analysis/export.py) bu biçimi okur: dizide {..} ya da [..], boolean true/false, ISO zaman.

public class CsvWriter
{
    private readonly StringBuilder _builder = new();

    public CsvWriter(params string[] header)
    {
        WriteRow(header);
    }

    public void WriteRow(params object?[] values)
    {
        _builder.Append(string.Join(",", values.Select(value => Escape(Format(value)))));
        _builder.Append('\n');
    }

    public override string ToString() => _builder.ToString();

    /// Tek bir değerin hücre metni (tırnaklamadan önce).
    public static string Format(object? value) => value switch
    {
        null => string.Empty,
        string text => text,
        bool flag => flag ? "true" : "false",
        DateTime dateTime => ToUtc(dateTime).ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture),
        DateTimeOffset dateTimeOffset => dateTimeOffset.UtcDateTime
            .ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture),
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        IEnumerable sequence => "{" + string.Join(",", sequence.Cast<object?>().Select(Format)) + "}",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    /// Veritabanından gelen zaman UTC'dir (timestamptz); türü belirtilmemişse UTC kabul edilir.
    private static DateTime ToUtc(DateTime dateTime) => dateTime.Kind switch
    {
        DateTimeKind.Utc => dateTime,
        DateTimeKind.Local => dateTime.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc),
    };

    private static string Escape(string cell) =>
        cell.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0
            ? "\"" + cell.Replace("\"", "\"\"") + "\""
            : cell;
}
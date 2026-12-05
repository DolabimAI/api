namespace DolApp.Application.Options;

/// appsettings > Study bölümü (C10). Veritabanına sütun eklenmeden ekip ve persona hesapları buradan işaretlenir
/// (API belgesi bölüm 5). E-postalar yalnızca yerel ayar dosyasında durur, depoya girmez.

public class StudyOptions
{
    /// Çalışma başlangıcı: participants.csv'deki yaş bu tarihe göre hesaplanır.
    public static readonly DateOnly DefaultStartDate = new(2026, 12, 7);

    /// Ekip üyelerinin hesapları → type "ekip".
    public IReadOnlyList<string> TeamEmails { get; init; } = Array.Empty<string>();

    /// Persona hesapları → type "persona".
    public IReadOnlyList<string> PersonaEmails { get; init; } = Array.Empty<string>();

    public DateOnly StartDate { get; init; } = DefaultStartDate;
}
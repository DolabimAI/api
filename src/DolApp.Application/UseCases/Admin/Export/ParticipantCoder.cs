using DolApp.Application.Options;
using DolApp.Core.Entities;

namespace DolApp.Application.UseCases.Admin.Export;

/// participants.csv'nin hesabı (C10; API belgesi bölüm 5, 4. Hafta Planı Z11). Veritabanına gitmez; birim testiyle denenir.
///   - Katılımcı kodu kayıt sırasına göre: K1, K2… (users.created_at, eşitlikte id). Hesap silinse de users satırı
///     kaldığı için kodlar her dışa aktarımda aynı kalır. Kod ile kişi arasındaki eşleşme dışa aktarılmaz.
///   - Yaş: çalışma başlangıcındaki (Study:StartDate) tam yaş. Silinmiş hesapta ya da doğum tarihi yoksa boş.
///   - Tür: e-posta Study:PersonaEmails'te ise persona, Study:TeamEmails'te ise ekip, değilse gercek (büyük/küçük harf
///     ve baştaki/sondaki boşluk fark etmez). İki listede birden olan e-posta persona sayılır; sayısı handler'a döner
///     (loga e-posta yazılmaz). Silinmiş hesabın e-postası boş olduğu için türü gercek görünür; bu yüzden ekip ve
///     persona hesapları çalışma bitene kadar silinmez.

public static class ParticipantCoder
{
    public const string RealType = "gercek";
    public const string TeamType = "ekip";
    public const string PersonaType = "persona";

    public static ParticipantAssignment Assign(IEnumerable<User> users, StudyOptions studyOptions)
    {
        var teamEmails = new HashSet<string>(studyOptions.TeamEmails.Select(Normalize), StringComparer.OrdinalIgnoreCase);
        var personaEmails = new HashSet<string>(studyOptions.PersonaEmails.Select(Normalize), StringComparer.OrdinalIgnoreCase);

        var participants = users
            .OrderBy(user => user.CreatedAt)
            .ThenBy(user => user.Id)
            .Select((user, index) => new Participant(
                user.Id,
                "K" + (index + 1),
                user.IsDeleted ? null : AgeAt(user.BirthDate, studyOptions.StartDate),
                TypeOf(user.Email, teamEmails, personaEmails),
                user.IsDeleted))
            .ToList();

        var emailsInBothLists = teamEmails.Count(personaEmails.Contains);
        return new ParticipantAssignment(participants, emailsInBothLists);
    }

    /// Verilen tarihteki tam yaş; doğum günü o gün ise yaşını doldurmuş sayılır.
    public static int? AgeAt(DateOnly? birthDate, DateOnly onDate)
    {
        if (birthDate is not DateOnly birth)
            return null;

        var age = onDate.Year - birth.Year;
        if (birth > onDate.AddYears(-age))
            age--;
        return age;
    }

    private static string TypeOf(string? email, HashSet<string> teamEmails, HashSet<string> personaEmails)
    {
        if (string.IsNullOrWhiteSpace(email))
            return RealType;

        var normalized = Normalize(email);
        if (personaEmails.Contains(normalized))
            return PersonaType;
        return teamEmails.Contains(normalized) ? TeamType : RealType;
    }

    private static string Normalize(string email) => email.Trim();
}

/// Bir katılımcının dışa aktarılan bilgileri. UserId yalnızca diğer dosyalarda kodu bulmak içindir, dışa aktarılmaz.

public record Participant(Guid UserId, string Code, int? AgeAtStart, string Type, bool IsDeleted)
{
    public bool IsTeam => Type == ParticipantCoder.TeamType;
    public bool IsPersona => Type == ParticipantCoder.PersonaType;
}

/// Kodlama sonucu; EmailsInBothLists > 0 ise ayar hatası var demektir (handler loga yazar).

public record ParticipantAssignment(List<Participant> Participants, int EmailsInBothLists);
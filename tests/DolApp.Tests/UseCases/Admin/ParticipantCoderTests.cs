using DolApp.Application.Options;
using DolApp.Application.UseCases.Admin.Export;
using DolApp.Core.Entities;

namespace DolApp.Tests.UseCases.Admin;

/// participants.csv'nin hesabı (C10): kayıt sırasına göre kod, çalışma başlangıcındaki yaş, tür (gercek / ekip / persona).
/// Çalışma başlangıcı 7 Aralık 2026.

public class ParticipantCoderTests
{
    private static readonly DateOnly StartDate = new(2026, 12, 7);

    [Fact]
    public void Assign_CodesFollowRegistrationOrder_TieBrokenById()
    {
        var first = CreateUser("a@x.com", created: new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc), id: 2);
        var third = CreateUser("c@x.com", created: new DateTime(2026, 11, 12, 9, 0, 0, DateTimeKind.Utc), id: 1);
        var secondTie = CreateUser("b@x.com", created: new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc), id: 3);

        var participants = ParticipantCoder.Assign(new[] { third, secondTie, first }, CreateStudy()).Participants;

        Assert.Equal(new[] { first.Id, secondTie.Id, third.Id }, participants.Select(participant => participant.UserId));
        Assert.Equal(new[] { "K1", "K2", "K3" }, participants.Select(participant => participant.Code));
    }

    [Fact]
    public void Assign_NewUserLater_DoesNotChangeExistingCodes()
    {
        var first = CreateUser("a@x.com", created: new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc), id: 1);
        var second = CreateUser("b@x.com", created: new DateTime(2026, 11, 11, 9, 0, 0, DateTimeKind.Utc), id: 2);
        var later = CreateUser("c@x.com", created: new DateTime(2026, 12, 8, 9, 0, 0, DateTimeKind.Utc), id: 3);

        var before = ParticipantCoder.Assign(new[] { first, second }, CreateStudy()).Participants;
        var after = ParticipantCoder.Assign(new[] { later, second, first }, CreateStudy()).Participants;

        Assert.Equal(before.Select(participant => participant.Code), after.Take(2).Select(participant => participant.Code));
        Assert.Equal("K3", after.Single(participant => participant.UserId == later.Id).Code);
    }

    [Theory]
    [InlineData(2000, 12, 7, 26)]   // doğum günü başlangıç günü: yaşını doldurmuş
    [InlineData(2000, 12, 8, 25)]   // bir gün sonra: henüz doldurmamış
    [InlineData(2008, 2, 29, 18)]   // artık yıl doğumlu
    public void AgeAt_UsesFullYearsOnStartDate(int year, int month, int day, int expectedAge)
    {
        Assert.Equal(expectedAge, ParticipantCoder.AgeAt(new DateOnly(year, month, day), StartDate));
    }

    [Fact]
    public void Assign_DeletedOrMissingBirthDate_HasEmptyAge()
    {
        var deleted = CreateUser(null, birthDate: new DateOnly(2000, 1, 1), isDeleted: true, id: 1);
        var noBirthDate = CreateUser("b@x.com", withoutBirthDate: true, id: 2);

        var participants = ParticipantCoder.Assign(new[] { deleted, noBirthDate }, CreateStudy()).Participants;

        Assert.All(participants, participant => Assert.Null(participant.AgeAtStart));
        Assert.True(participants.Single(participant => participant.UserId == deleted.Id).IsDeleted);
    }

    [Fact]
    public void Assign_TypeFromListsIgnoringCaseAndSpaces_DeletedIsReal()
    {
        var study = CreateStudy(team: new[] { " Ekip@Dolapp.com " }, persona: new[] { "persona1@dolapp.com" });
        var team = CreateUser("ekip@dolapp.com", id: 1);
        var persona = CreateUser("PERSONA1@dolapp.com", id: 2);
        var real = CreateUser("katilimci@x.com", id: 3);
        var deleted = CreateUser(null, isDeleted: true, id: 4);

        var participants = ParticipantCoder.Assign(new[] { team, persona, real, deleted }, study).Participants
            .ToDictionary(participant => participant.UserId);

        Assert.Equal(ParticipantCoder.TeamType, participants[team.Id].Type);
        Assert.True(participants[team.Id].IsTeam);
        Assert.Equal(ParticipantCoder.PersonaType, participants[persona.Id].Type);
        Assert.True(participants[persona.Id].IsPersona);
        Assert.Equal(ParticipantCoder.RealType, participants[real.Id].Type);
        Assert.Equal(ParticipantCoder.RealType, participants[deleted.Id].Type);
    }

    [Fact]
    public void Assign_EmailInBothLists_IsPersonaAndCounted()
    {
        var study = CreateStudy(team: new[] { "iki@dolapp.com" }, persona: new[] { "IKI@dolapp.com" });
        var user = CreateUser("iki@dolapp.com", id: 1);

        var assignment = ParticipantCoder.Assign(new[] { user }, study);

        Assert.Equal(ParticipantCoder.PersonaType, assignment.Participants.Single().Type);
        Assert.Equal(1, assignment.EmailsInBothLists);
    }

    private static StudyOptions CreateStudy(string[]? team = null, string[]? persona = null) =>
        new()
        {
            TeamEmails = team ?? Array.Empty<string>(),
            PersonaEmails = persona ?? Array.Empty<string>(),
            StartDate = StartDate,
        };

    private static User CreateUser(
        string? email, DateTime? created = null, DateOnly? birthDate = null, bool isDeleted = false, int id = 1,
        bool withoutBirthDate = false) =>
        new()
        {
            Id = new Guid(id, 0, 0, new byte[8]),
            Email = email,
            BirthDate = withoutBirthDate ? null : birthDate ?? new DateOnly(2000, 1, 1),
            IsDeleted = isDeleted,
            CreatedAt = created ?? new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc).AddMinutes(id),
        };
}
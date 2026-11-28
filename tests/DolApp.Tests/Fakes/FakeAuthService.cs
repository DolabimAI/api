using DolApp.Application.Interfaces;
using DolApp.Application.Models;

namespace DolApp.Tests.Fakes;

/// IAuthService'in test için sahte hali: Supabase'e gitmez.
/// Hangi adımın hata vereceği test içinde ayarlanır; silinen hesaplar DeletedUserIds listesinde tutulur.

public class FakeAuthService : IAuthService
{
    public Guid CreatedUserId { get; } = Guid.NewGuid();

    /// Doluysa ilgili metot bu hatayı verir.
    public Exception? CreateUserException { get; set; }
    public Exception? SignInException { get; set; }
    public Exception? DeleteUserException { get; set; }
    public Exception? UpdatePasswordException { get; set; }

    /// UpdatePasswordAsync hangi (id, yeni şifre) ile çağrıldı?
    public List<(Guid UserId, string NewPassword)> UpdatedPasswords { get; } = new();

    /// DeleteUserAsync hangi id'lerle çağrıldı?
    public List<Guid> DeletedUserIds { get; } = new();

    public Task<Guid> CreateUserAsync(string email, string password, CancellationToken cancellationToken)
    {
        if (CreateUserException is not null)
            return Task.FromException<Guid>(CreateUserException);

        return Task.FromResult(CreatedUserId);
    }

    public Task DeleteUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (DeleteUserException is not null)
            return Task.FromException(DeleteUserException);

        DeletedUserIds.Add(userId);
        return Task.CompletedTask;
    }

    public Task UpdatePasswordAsync(Guid userId, string newPassword, CancellationToken cancellationToken)
    {
        if (UpdatePasswordException is not null)
            return Task.FromException(UpdatePasswordException);

        UpdatedPasswords.Add((userId, newPassword));
        return Task.CompletedTask;
    }

    public Task<AuthSession> SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        if (SignInException is not null)
            return Task.FromException<AuthSession>(SignInException);

        var authSession = new AuthSession(
            CreatedUserId,
            "sahte-token",
            new DateTimeOffset(2026, 11, 21, 12, 0, 0, TimeSpan.Zero));
        return Task.FromResult(authSession);
    }
}
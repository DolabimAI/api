using DolApp.Application.Interfaces;
using DolApp.Core.Entities;

namespace DolApp.Tests.Fakes;

/// IUserRepository'nin test için sahte hali: veritabanına gitmez.
/// Yazılan kullanıcılar AddedUsers listesinde tutulur. C9 testleri için ExistingUser ve SaveChanges sayacı var. Kullanılmayan metotlar hata verir;
/// böylece handler beklenmedik bir metodu çağırırsa test bunu hemen gösterir.

public class FakeUserRepository : IUserRepository
{
    /// Doluysa AddWithWardrobeAsync bu hatayı verir (veritabanı yazımı başarısız).
    public Exception? AddWithWardrobeException { get; set; }

    public List<User> AddedUsers { get; } = new();

    /// GetActiveByIdAsync ve GetActiveForUpdateAsync bunu döner (C9 testleri). Testte hesap silinmiş sayılmaz.
    public User? ExistingUser { get; set; }

    /// Doluysa SaveChangesAsync bu hatayı verir.
    public Exception? SaveChangesException { get; set; }

    /// SaveChangesAsync kaç kez başarıyla çağrıldı?
    public int SaveChangesCount { get; private set; }

    public Task AddWithWardrobeAsync(User user, CancellationToken cancellationToken)
    {
        if (AddWithWardrobeException is not null)
            return Task.FromException(AddWithWardrobeException);

        AddedUsers.Add(user);
        return Task.CompletedTask;
    }

    public Task<bool> IsActiveAsync(Guid userId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("Bu testte kullanılmıyor.");
    }

    public Task<User?> GetActiveByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(ExistingUser?.Id == userId ? ExistingUser : null);
    }

    public Task<User?> GetActiveWithDefaultLocationAsync(Guid userId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("Bu testte kullanılmıyor.");
    }

    public Task<User?> GetActiveForUpdateAsync(Guid userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(ExistingUser?.Id == userId ? ExistingUser : null);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (SaveChangesException is not null)
            return Task.FromException(SaveChangesException);

        SaveChangesCount++;
        return Task.CompletedTask;
    }
}
using DolApp.Application.Interfaces;

namespace DolApp.Tests.Fakes;

/// IImageStorage'ın test için sahte hali: depoya gitmez. Silinen yollar DeletedPaths'te tutulur.
/// Kullanılmayan metotlar hata verir.

public class FakeImageStorage : IImageStorage
{
    /// Doluysa DeleteAsync bu hatayı verir.
    public Exception? DeleteException { get; set; }

    public List<string> DeletedPaths { get; } = new();

    public Task DeleteAsync(string imagePath, CancellationToken cancellationToken)
    {
        if (DeleteException is not null)
            return Task.FromException(DeleteException);

        DeletedPaths.Add(imagePath);
        return Task.CompletedTask;
    }

    /// Süreli bağlantının taklidi: yolun önüne sabit bir adres eklenir.
    public Task<string?> CreateSignedUrlAsync(string imagePath, CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>($"https://depo.test/{imagePath}");
    }

    public Task<IReadOnlyDictionary<string, string>> CreateSignedUrlsAsync(
        IReadOnlyCollection<string> imagePaths, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("Bu testte kullanılmıyor.");
    }
}
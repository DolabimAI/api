using DolApp.Application.Interfaces;
using DolApp.Core.Entities;

namespace DolApp.Tests.Fakes;

/// IClothingRepository'nin test için sahte hali: yalnızca C9'un kullandığı metot çalışır (ClothesWithImage listesi).
/// Değişiklikler nesnelerin üzerinde kalır; kaydetme IUserRepository.SaveChangesAsync ile (aynı DbContext) yapılır.

public class FakeClothingRepository : IClothingRepository
{
    public List<Clothe> ClothesWithImage { get; } = new();

    public Task<List<Clothe>> GetWithImageForUpdateAsync(long wardrobeId, CancellationToken cancellationToken)
    {
        return Task.FromResult(ClothesWithImage.Where(clothe => clothe.WardrobeId == wardrobeId && clothe.ImagePath != null).ToList());
    }

    public Task<List<Clothe>> GetDraftsAsync(long wardrobeId, long draftStatusId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task DeleteAsync(IReadOnlyCollection<Clothe> clothes, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task AddWithPredictionAsync(Clothe clothe, ModelPrediction modelPrediction, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task<Clothe?> GetForUpdateAsync(long clothingId, long wardrobeId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task<List<Clothe>> GetApprovedAsync(long wardrobeId, long approvedStatusId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task<List<Clothe>> GetByIdsAsync(long wardrobeId, List<long> clothingIds, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");
}
using DolApp.Application.Interfaces;
using DolApp.Core.Entities;

namespace DolApp.Tests.Fakes;

/// IClothingRepository'nin test için sahte hali: veritabanına gitmez.
///   C9: GetWithImageForUpdateAsync, ClothesWithImage listesinden (kaydetme IUserRepository.SaveChangesAsync ile).
///   C3 (Z5): Clothes listesi dolabın parçalarıdır; sahiplik gerçek depodaki gibi dolap id'siyle süzülür.
///   Silinen, eklenen parçalar ve SaveChanges sayısı testte kontrol edilir. Kullanılmayan metot hata verir.

public class FakeClothingRepository : IClothingRepository
{
    public List<Clothe> ClothesWithImage { get; } = new();

    /// C3 testlerinin parçaları (her dolaptan).
    public List<Clothe> Clothes { get; } = new();

    public List<Clothe> DeletedClothes { get; } = new();
    public List<(Clothe Clothe, ModelPrediction ModelPrediction)> AddedClothes { get; } = new();
    public int SaveChangesCount { get; private set; }

    public Task<List<Clothe>> GetWithImageForUpdateAsync(long wardrobeId, CancellationToken cancellationToken)
    {
        return Task.FromResult(ClothesWithImage.Where(clothe => clothe.WardrobeId == wardrobeId && clothe.ImagePath != null).ToList());
    }

    public Task<List<Clothe>> GetDraftsAsync(long wardrobeId, long draftStatusId, CancellationToken cancellationToken) =>
        Task.FromResult(Clothes.Where(clothe => clothe.WardrobeId == wardrobeId && clothe.StatusId == draftStatusId).ToList());

    public Task DeleteAsync(IReadOnlyCollection<Clothe> clothes, CancellationToken cancellationToken)
    {
        foreach (var clothe in clothes)
        {
            Clothes.Remove(clothe);
            DeletedClothes.Add(clothe);
        }
        return Task.CompletedTask;
    }

    public Task AddWithPredictionAsync(Clothe clothe, ModelPrediction modelPrediction, CancellationToken cancellationToken)
    {
        AddedClothes.Add((clothe, modelPrediction));
        return Task.CompletedTask;
    }

    /// Gerçek depodaki gibi: parça başka dolaptaysa null (uç 404 döner, T-17).
    public Task<Clothe?> GetForUpdateAsync(long clothingId, long wardrobeId, CancellationToken cancellationToken) =>
        Task.FromResult(Clothes.FirstOrDefault(clothe => clothe.Id == clothingId && clothe.WardrobeId == wardrobeId));

    public Task<List<Clothe>> GetApprovedAsync(long wardrobeId, long approvedStatusId, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }

    public Task<List<Clothe>> GetByIdsAsync(long wardrobeId, List<long> clothingIds, CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");
}
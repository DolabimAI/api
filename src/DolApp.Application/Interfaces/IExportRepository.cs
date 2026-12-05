using DolApp.Core.Entities;

namespace DolApp.Application.Interfaces;

/// Dışa aktarmanın (C10) okumaları. Yalnızca okur, hiçbir şey yazmaz; bütün sonuçlar takipsiz ve id sırasıyla.
/// Kişisel alanlar veritabanından hiç okunmaz ya da yalnızca bellekte kullanılır:
///   - Kullanıcının adı ve soyadı okunmaz; e-posta (tür için) ve doğum tarihi (yaş için) bellekte kalır, dışa aktarılmaz.
///   - Parçaların görsel yolu (image_path) okunmaz.
/// Liste tabloları ILookupRepository'den (önbellekli) alınır.

public interface IExportRepository
{
    /// Bütün kullanıcılar, silinmişler dahil: yalnızca Id, Email, BirthDate, IsDeleted, CreatedAt dolu.
    Task<List<User>> GetUsersAsync(CancellationToken cancellationToken);

    /// Dolap id → kullanıcı id (clothes.csv'de dolap yerine katılımcı kodu yazmak için).
    Task<Dictionary<long, Guid>> GetWardrobeOwnersAsync(CancellationToken cancellationToken);

    Task<List<ComparisonSession>> GetSessionsAsync(CancellationToken cancellationToken);

    Task<List<Comparison>> GetComparisonsAsync(CancellationToken cancellationToken);

    Task<List<OutfitChange>> GetOutfitChangesAsync(CancellationToken cancellationToken);

    /// Taslak olmayan parçalar (onaylı ve silinmiş); ImagePath boş gelir.
    Task<List<Clothe>> GetClothesAsync(long draftStatusId, CancellationToken cancellationToken);

    /// Taslak olmayan parçaların model tahminleri.
    Task<List<ModelPrediction>> GetModelPredictionsAsync(long draftStatusId, CancellationToken cancellationToken);

    /// Taslak olmayan parçaların etiket düzeltmeleri.
    Task<List<LabelChange>> GetLabelChangesAsync(long draftStatusId, CancellationToken cancellationToken);
}
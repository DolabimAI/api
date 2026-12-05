using DolApp.Core.Entities;

namespace DolApp.Application.Interfaces;

/// Karşılaştırma oturumları ve kartları (comparison_sessions, comparisons). C5 ile başlar; C6 ve C7 kullanır, C10 da kullanacak.
/// Yazma kalıbı: metotlar yalnızca ekler ya da takipli satır döner; SaveChangesAsync hepsini tek seferde yazar (tek işlem).
/// Sahiplik oturum üzerinden sağlanır: yalnızca kullanıcının kendi oturumlarındaki kartlar döner.

public interface IComparisonRepository
{
    /// Kullanıcının tepki bekleyen (BEKLIYOR) kartları; normalde en fazla bir tane. Takipli döner:
    /// C5 yeni istekte bunları TEPKISIZ yapar ve yeni oturumla birlikte SaveChangesAsync ile yazar.
    Task<List<Comparison>> GetPendingAsync(Guid userId, long pendingResultId, CancellationToken cancellationToken);

    /// Öğrenmeye giren ve tamamlanmış (completed_at dolu) kararlar, kullanıcının bütün oturumlarından,
    /// eskiden yeniye (completed_at, eşitlikte id). Oturumla (karar anındaki bağlam) birlikte, takipsiz.
    Task<List<Comparison>> GetLearningHistoryAsync(
        Guid userId, List<long> learningResultIds, CancellationToken cancellationToken);

    /// Yeni oturumu ve Comparisons listesine eklenmiş kartları ekler; veritabanına yazmaz (SaveChangesAsync).
    void AddSession(ComparisonSession session);

    /// Kullanıcının kendi oturumundaki kart, oturumuyla birlikte. Takipsiz.
    /// Kart yoksa ya da başka bir kullanıcınınsa null; uç 404 döner (sahiplik kuralı, T-17).
    Task<Comparison?> GetForUserAsync(long comparisonId, Guid userId, CancellationToken cancellationToken);

    /// Oturumdaki bütün kartlar, sıra numarasıyla. Takipsiz. C6: bu oturumda reddedilen kombinler ve yeni kartın sıra no'su.
    Task<List<Comparison>> GetBySessionAsync(long sessionId, CancellationToken cancellationToken);

    /// Kart hâlâ BEKLIYOR ise sonucu ve selected_at'i yazar. Kontrol ve yazma veritabanında tek komuttur:
    /// aynı anda iki istek gelirse (çift tıklama, T-23) yalnızca biri yazar. Yazdıysa true, kart artık BEKLIYOR değilse false.
    Task<bool> TrySelectAsync(long comparisonId, long pendingResultId, long selectedResultId, DateTime selectedAtUtc,CancellationToken cancellationToken);

    /// Kart hâlâ BEKLIYOR ise HICBIRI ve completed_at'i yazar; nextComparison verilmişse aynı işlemde onu da ekler.
    /// Yazdıysa true. Kart artık BEKLIYOR değilse ya da aynı sıra no'lu kart başka bir istekte yazıldıysa false
    /// ve hiçbir şey yazılmaz (T-23).
    Task<bool> TryRejectBothAsync(long comparisonId, long pendingResultId, long neitherResultId, DateTime completedAtUtc, Comparison? nextComparison, CancellationToken cancellationToken);

    /// Kartın parça değişiklikleri (outfit_changes, C8 yazar), order_no sırasıyla. Takipsiz. C7: değişiklik var mı, son kombin.
    Task<List<OutfitChange>> GetOutfitChangesAsync(long comparisonId, CancellationToken cancellationToken);

    /// Kartın sonucu hâlâ expectedResultId ise parça değişikliği satırını (outfit_changes) ekler (C8). Tek işlem:
    /// önce kart satırı sonucu değiştirmeyen koşullu bir UPDATE ile kilitlenir, sonra satır eklenir. Python'u beklerken
    /// kart sonuçlandıysa (son karar ya da TEPKISIZ) ya da aynı order_no başka bir istekte yazıldıysa
    /// ((comparison_id, order_no) tekil kuralı) false döner ve hiçbir şey yazılmaz. Yazdıysa true.
    Task<bool> TryAddOutfitChangeAsync(OutfitChange outfitChange, long expectedResultId, CancellationToken cancellationToken);

    /// Kartın sonucu hâlâ currentResultId ise son sonucu, final_outfit'i ve completed_at'i yazar (C7). Kontrol ve yazma
    /// veritabanında tek komuttur: aynı anda iki istek gelirse yalnızca biri yazar. Yazdıysa true, sonuç değişmişse false.
    Task<bool> TryCompleteAsync(long comparisonId, long currentResultId, long finalResultId, List<long> finalOutfit, DateTime completedAtUtc,CancellationToken cancellationToken);

    /// Takipteki bütün değişiklikleri (eklenen oturum ve kartlar, değişen sonuçlar) tek SaveChanges ile yazar = tek işlem.
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
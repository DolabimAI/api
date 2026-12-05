using DolApp.Application.Models;

namespace DolApp.Application.Interfaces;

/// Kombin önerisini Python'un /recommend ucundan (A3 sözleşmesi §6), parça değiştirmeyi /swap ucundan (§7) alır.
/// İki kart (Kural ve Öğrenen) tek çağrıda, aynı aday havuzundan gelir. Veritabanına C# yazar; Python yalnızca hesaplar.
/// Gerçek istemci PythonOutfitRecommender; ayarla FakeOutfitRecommender kullanılabilir (Python:UseFakeRecommender).

public interface IOutfitRecommender
{
    /// Aday yoksa hata fırlatmaz, HasCandidates = false döner: C5 bunu 422 no_candidates'e,
    /// C6 (İkisi de olmaz) { noMoreCandidates: true } cevabına çevirir.
    /// Python hata verirse, cevap sözleşmeye uymazsa ya da süre aşılırsa 502 recommendation_failed fırlatır.
    Task<OutfitRecommendationResult> RecommendAsync(OutfitRecommendationRequest request, CancellationToken cancellationToken);

    /// Seçilen kombinde tek bir yer (ana parça ya da aksesuar) için yeni parça ister (A3 sözleşmesi §7, C8).
    /// Uygun parça yoksa hata fırlatmaz, HasAlternative = false döner: C8 bunu { newItem: null, noAlternative: true }
    /// cevabına çevirir ve hiçbir şey yazmaz. Aksesuar kaldırma bu metoda gelmez (Python'a gitmez, C# yapar).
    /// Python hata verirse, cevap sözleşmeye uymazsa ya da süre aşılırsa 502 recommendation_failed fırlatır.
    Task<OutfitSwapResult> SwapAsync(OutfitSwapRequest request, CancellationToken cancellationToken);
}
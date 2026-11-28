using DolApp.Core.Constants;
using DolApp.Core.Entities;

namespace DolApp.Application.UseCases.Comparisons.Common;

/// Son kararın hesabı (C7, API belgesi bölüm 4 "complete"). Veritabanına gitmez; birim testiyle denenir.
///   - liked ve ana parçada değişiklik yok → _TEMIZ
///   - liked ve ana parçada değişiklik var → _DEGISIKLIKLE
///   - not_liked (değişiklik fark etmez) → _RED
/// Ön ek kombinin kaynağıdır: KURAL_, OGRENEN_ ya da tek kartta AYNI_. Toplam 9 sonuç.
/// Aksesuar değişiklikleri (yöntemi ortak_kural) "değişiklik var" sayılmaz.

public static class ComparisonOutcome
{
    public const string Liked = "liked";
    public const string NotLiked = "not_liked";

    /// Kaynağın kombini: kural ve tek kart için kural kombini (tek kartta ikisi aynı), öğrenen için öğrenen kombini.
    public static List<long> OutfitOf(Comparison comparison, OutfitSource source) =>
        source == OutfitSource.Learned ? comparison.LearnedOutfit : comparison.RuleOutfit;

    /// Ana parçada değişiklik: yöntemi ortak_kural olmayan en az bir outfit_changes satırı.
    public static bool HasMainChange(IEnumerable<OutfitChange> outfitChanges, long sharedRuleMethodId) =>
        outfitChanges.Any(outfitChange => outfitChange.MethodId != sharedRuleMethodId);

    /// result_statuses.value karşılığı.
    public static string ResultValue(OutfitSource source, string decision, bool hasMainChange)
    {
        var liked = decision == Liked;
        return source switch
        {
            OutfitSource.Rule => !liked ? ResultStatusValues.RuleRejected
                : hasMainChange ? ResultStatusValues.RuleWithChanges : ResultStatusValues.RuleClean,
            OutfitSource.Learned => !liked ? ResultStatusValues.LearnedRejected
                : hasMainChange ? ResultStatusValues.LearnedWithChanges : ResultStatusValues.LearnedClean,
            _ => !liked ? ResultStatusValues.SameRejected
                : hasMainChange ? ResultStatusValues.SameWithChanges : ResultStatusValues.SameClean,
        };
    }

    /// final_outfit: kombin + aksesuarlar, ardından değişiklikler order_no sırasıyla uygulanır. Eski parçanın yerine
    /// yenisi gelir (sıra korunur); yeni parça boşsa (aksesuar kaldırma) eski parça çıkarılır. Art arda değişiklikte
    /// ikinci satırın eski parçası birincinin yeni parçasıdır. Eski parça listede yoksa satır atlanır (C8 buna izin vermez).
    public static List<long> BuildFinalOutfit(
        IEnumerable<long> outfit, IEnumerable<long>? accessories, IEnumerable<OutfitChange> outfitChanges)
    {
        var finalOutfit = outfit.Concat(accessories ?? Enumerable.Empty<long>()).ToList();

        foreach (var outfitChange in outfitChanges.OrderBy(outfitChange => outfitChange.OrderNo))
        {
            var index = finalOutfit.IndexOf(outfitChange.OldItemId);
            if (index < 0)
                continue;

            if (outfitChange.NewItemId is long newItemId)
                finalOutfit[index] = newItemId;
            else
                finalOutfit.RemoveAt(index);
        }

        return finalOutfit;
    }
}
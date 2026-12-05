using DolApp.Application.Models;
using DolApp.Core.Constants;
using DolApp.Core.Entities;

namespace DolApp.Application.UseCases.Comparisons.Common;

/// Parça değiştirme (C8) isteğinin saf hesapları. Veritabanına gitmez; birim testiyle denenir.
/// Handler bunlarla Python /swap isteğini (A3 sözleşmesi §7) ve yazılacak outfit_changes satırını kurar.

public static class SwapPlanner
{
    /// Kombinin o anki hâli: kartın kombini ve aksesuarları, bu kartın değişiklikleri order_no sırasıyla uygulanmış.
    /// Eski parçanın yerine yenisi gelir (sıra korunur); yeni parça boşsa (aksesuar kaldırma) eski parça çıkarılır.
    /// Art arda değişiklikte ikinci satırın eski parçası birincinin yeni parçasıdır. Ana parçalar ve aksesuarlar ayrı
    /// listelerde tutulur (Python ikisini ayrı ister); birleşimi C7'deki ComparisonOutcome.BuildFinalOutfit ile aynıdır.
    /// Şablon: ana parçalardan biri tek parçaysa tek_parca, yoksa ust_alt (categoryByItemId: parça id'si → categories.value).
    public static SwapCurrentOutfit BuildCurrentOutfit(
        IEnumerable<long> outfit,
        IEnumerable<long>? accessories,
        IEnumerable<OutfitChange> outfitChanges,
        IReadOnlyDictionary<long, string> categoryByItemId)
    {
        var itemIds = outfit.ToList();
        var accessoryIds = (accessories ?? Enumerable.Empty<long>()).ToList();

        foreach (var outfitChange in outfitChanges.OrderBy(outfitChange => outfitChange.OrderNo))
        {
            var list = itemIds.Contains(outfitChange.OldItemId) ? itemIds
                : accessoryIds.Contains(outfitChange.OldItemId) ? accessoryIds
                : null;
            if (list is null)
                continue;   // C8 böyle bir satır yazmaz; C7'deki gibi atlanır

            var index = list.IndexOf(outfitChange.OldItemId);
            if (outfitChange.NewItemId is long newItemId)
                list[index] = newItemId;
            else
                list.RemoveAt(index);
        }

        var isOnePiece = itemIds.Any(itemId =>
            categoryByItemId.TryGetValue(itemId, out var category) && category == CategoryValues.OnePiece);

        return new SwapCurrentOutfit
        {
            Template = isOnePiece ? OutfitTemplateValues.OnePiece : OutfitTemplateValues.TopAndBottom,
            ItemIds = itemIds,
            AccessoryIds = accessoryIds,
        };
    }

    /// Kombinin o anki ana parçaları arasında verilen kategorideki parça; yoksa null (uç 400 invalid_id döner).
    /// Aksesuar kategorisi ana parçalarda olmadığı için categoryId ile aksesuar istenirse de null döner.
    public static long? FindItemOfCategory(
        IEnumerable<long> itemIds, IReadOnlyDictionary<long, string> categoryByItemId, string category)
    {
        foreach (var itemId in itemIds)
        {
            if (categoryByItemId.TryGetValue(itemId, out var itemCategory) && itemCategory == category)
                return itemId;
        }

        return null;
    }

    /// Python'a giden dışlanacak parçalar: değişecek parça ve bu kartta daha önce değiştirilmiş bütün parçalar
    /// (outfit_changes.old_item_id), tekrarsız.
    public static List<long> ExcludedItemIds(long targetItemId, IEnumerable<OutfitChange> outfitChanges) =>
        outfitChanges
            .OrderBy(outfitChange => outfitChange.OrderNo)
            .Select(outfitChange => outfitChange.OldItemId)
            .Prepend(targetItemId)
            .Distinct()
            .ToList();

    /// Yazılacak satırın sıra numarası: kartın en büyük order_no'su + 1; değişiklik yoksa 1.
    public static int NextOrderNo(IEnumerable<OutfitChange> outfitChanges) =>
        outfitChanges.Select(outfitChange => outfitChange.OrderNo).DefaultIfEmpty(0).Max() + 1;

    /// Yöntem (methods.value): aksesuarda ortak_kural; ana parçada seçilen kartın yöntemi, tek kartta kural.
    public static string MethodValue(OutfitSource source, bool isAccessory) =>
        isAccessory ? MethodValues.SharedRule
        : source == OutfitSource.Learned ? MethodValues.Learned
        : MethodValues.Rule;
}
using DolApp.Core.Entities;
using DolApp.Core.Errors;

namespace DolApp.Application.UseCases.Comparisons.Common;

/// Bir karşılaştırma kartı üzerindeki kurallar (C6, C7, C8). Veritabanına gitmez; birim testiyle denenir.
/// Hangi kombinin solda durduğu yalnızca left_method_id'den anlaşılır: sol = left_method_id'nin yöntemi, sağ = diğeri.

public static class ComparisonRules
{
    public const string Left = "left";
    public const string Right = "right";

    /// İki yöntem aynı kombini seçtiyse (sıra farkı önemsiz) tek kart gösterilmiştir.
    public static bool IsSingleCard(Comparison comparison) =>
        comparison.RuleOutfit.ToHashSet().SetEquals(comparison.LearnedOutfit);

    /// Seçilen taraftaki kartın kural kartı olup olmadığı.
    public static bool IsRuleSide(Comparison comparison, string side, long ruleMethodId)
    {
        var ruleIsLeft = comparison.LeftMethodId == ruleMethodId;
        return side == Left ? ruleIsLeft : !ruleIsLeft;
    }

    /// Seçilen taraftaki kombinin ana parçaları.
    public static List<long> OutfitOfSide(Comparison comparison, string side, long ruleMethodId) =>
        IsRuleSide(comparison, side, ruleMethodId) ? comparison.RuleOutfit : comparison.LearnedOutfit;

    /// Parça değiştirmenin (C8) açık olduğu kart ve kombinin kaynağı. Kural son kararla (C7, CompleteComparisonHandler) aynı:
    ///   - tek kart ve BEKLIYOR → Same (tek kart seçilmeden değiştirilir),
    ///   - iki kart ve KURAL_SECILDI / OGRENEN_SECILDI → Rule / Learned,
    ///   - iki kart ve hâlâ BEKLIYOR → 409 not_selected,
    ///   - diğer her durum (son karar verilmiş, HICBIRI, TEPKISIZ) → 409 already_answered.
    /// C7'nin handler'ı bu metodu kullanmaz (dondurmadan önce test edilmiş koda dokunulmadı); iki kural aynı tutulmalı.
    public static OutfitSource ResolveOpenSource(
        Comparison comparison, long pendingResultId, long ruleSelectedResultId, long learnedSelectedResultId)
    {
        if (IsSingleCard(comparison))
        {
            if (comparison.ResultId != pendingResultId)
                throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);
            return OutfitSource.Same;
        }

        if (comparison.ResultId == pendingResultId)
            throw new AppException(409, ErrorCodes.NotSelected, ErrorMessages.NotSelected);
        if (comparison.ResultId == ruleSelectedResultId)
            return OutfitSource.Rule;
        if (comparison.ResultId == learnedSelectedResultId)
            return OutfitSource.Learned;

        throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);
    }

    /// "İkisi de olmaz" sonrası Python'a giden redler: oturumda daha önce HICBIRI olmuş kartların iki kombini
    /// ve şu anki kartın iki kombini (ana parçalar; aksesuar zaten bu listelerde yok). Aynı kombin bir kez yer alır.
    public static List<List<long>> CollectRejectedOutfits(
        IEnumerable<Comparison> sessionComparisons, long neitherResultId, Comparison currentComparison)
    {
        var rejectedOutfits = new List<List<long>>();
        var rejectedComparisons = sessionComparisons
            .Where(comparison => comparison.ResultId == neitherResultId && comparison.Id != currentComparison.Id)
            .Append(currentComparison);

        foreach (var comparison in rejectedComparisons)
        {
            foreach (var outfit in new[] { comparison.RuleOutfit, comparison.LearnedOutfit })
            {
                if (!rejectedOutfits.Any(rejected => rejected.ToHashSet().SetEquals(outfit)))
                    rejectedOutfits.Add(outfit.ToList());
            }
        }

        return rejectedOutfits;
    }
}
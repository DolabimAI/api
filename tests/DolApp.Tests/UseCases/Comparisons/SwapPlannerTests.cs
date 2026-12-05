using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Constants;
using DolApp.Core.Entities;
using DolApp.Core.Errors;

namespace DolApp.Tests.UseCases.Comparisons;

/// Parça değiştirmenin (C8) saf hesapları: kartın açık olup olmadığı ve kaynağı, kombinin o anki hâli,
/// hedef parça, dışlananlar, sıra numarası ve yöntem.
/// Sonuç id'leri: 10 BEKLIYOR, 11 HICBIRI, 12 KURAL_SECILDI, 13 OGRENEN_SECILDI, 14 KURAL_TEMIZ, 15 TEPKISIZ.
/// Parçalar: üst 18, 19, 20 · alt 26 · ayakkabı 36 · dış 32 · tek parça 50 · aksesuar 40, 41.

public class SwapPlannerTests
{
    private const long Pending = 10;
    private const long Neither = 11;
    private const long RuleSelected = 12;
    private const long LearnedSelected = 13;
    private const long RuleClean = 14;
    private const long Unanswered = 15;

    private static readonly Dictionary<long, string> CategoryByItemId = new()
    {
        [18] = CategoryValues.Top,
        [19] = CategoryValues.Top,
        [20] = CategoryValues.Top,
        [26] = CategoryValues.Bottom,
        [36] = CategoryValues.Shoes,
        [32] = CategoryValues.Outer,
        [50] = CategoryValues.OnePiece,
        [40] = CategoryValues.Accessory,
        [41] = CategoryValues.Accessory,
    };

    [Fact]
    public void ResolveOpenSource_SingleCardPending_ReturnsSame()
    {
        var comparison = CreateComparison(Pending, rule: new() { 18, 26, 36 }, learned: new() { 36, 18, 26 });

        Assert.Equal(OutfitSource.Same, ResolveOpenSource(comparison));
    }

    [Fact]
    public void ResolveOpenSource_TwoCardsSelected_ReturnsSelectedSource()
    {
        Assert.Equal(OutfitSource.Rule, ResolveOpenSource(CreateTwoCardComparison(RuleSelected)));
        Assert.Equal(OutfitSource.Learned, ResolveOpenSource(CreateTwoCardComparison(LearnedSelected)));
    }

    [Fact]
    public void ResolveOpenSource_TwoCardsStillPending_Throws409NotSelected()
    {
        var appException = Assert.Throws<AppException>(() => ResolveOpenSource(CreateTwoCardComparison(Pending)));

        Assert.Equal(409, appException.StatusCode);
        Assert.Equal(ErrorCodes.NotSelected, appException.Code);
    }

    [Theory]
    [InlineData(RuleClean)]
    [InlineData(Neither)]
    [InlineData(Unanswered)]
    public void ResolveOpenSource_TwoCardsAnswered_Throws409AlreadyAnswered(long resultId)
    {
        var appException = Assert.Throws<AppException>(() => ResolveOpenSource(CreateTwoCardComparison(resultId)));

        Assert.Equal(409, appException.StatusCode);
        Assert.Equal(ErrorCodes.AlreadyAnswered, appException.Code);
    }

    [Fact]
    public void ResolveOpenSource_SingleCardAlreadyCompleted_Throws409AlreadyAnswered()
    {
        var comparison = CreateComparison(RuleClean, rule: new() { 18, 26, 36 }, learned: new() { 18, 26, 36 });

        var appException = Assert.Throws<AppException>(() => ResolveOpenSource(comparison));

        Assert.Equal(ErrorCodes.AlreadyAnswered, appException.Code);
    }

    [Fact]
    public void BuildCurrentOutfit_WithoutChanges_KeepsCardOutfitAndAccessories()
    {
        var currentOutfit = SwapPlanner.BuildCurrentOutfit(
            new List<long> { 18, 26, 36, 32 }, new List<long> { 40 }, new List<OutfitChange>(), CategoryByItemId);

        Assert.Equal(OutfitTemplateValues.TopAndBottom, currentOutfit.Template);
        Assert.Equal(new List<long> { 18, 26, 36, 32 }, currentOutfit.ItemIds);
        Assert.Equal(new List<long> { 40 }, currentOutfit.AccessoryIds);
    }

    [Fact]
    public void BuildCurrentOutfit_AppliesChangesInOrder_SameAsFinalOutfit()
    {
        // Üst iki kez değişti (18 → 19 → 20; ikincinin eski parçası birincinin yenisi), aksesuar 40 kaldırıldı.
        // Satırlar sırasız verilir; order_no'ya göre uygulanmalı.
        var outfitChanges = new List<OutfitChange>
        {
            CreateOutfitChange(orderNo: 3, oldItemId: 40, newItemId: null),
            CreateOutfitChange(orderNo: 1, oldItemId: 18, newItemId: 19),
            CreateOutfitChange(orderNo: 2, oldItemId: 19, newItemId: 20),
        };

        var currentOutfit = SwapPlanner.BuildCurrentOutfit(
            new List<long> { 18, 26, 36 }, new List<long> { 40 }, outfitChanges, CategoryByItemId);

        Assert.Equal(new List<long> { 20, 26, 36 }, currentOutfit.ItemIds);
        Assert.Empty(currentOutfit.AccessoryIds);
        // C7'nin son kombini ile aynı sonuç (ana parçalar + aksesuarlar).
        Assert.Equal(
            ComparisonOutcome.BuildFinalOutfit(new List<long> { 18, 26, 36 }, new List<long> { 40 }, outfitChanges),
            currentOutfit.ItemIds.Concat(currentOutfit.AccessoryIds).ToList());
    }

    [Fact]
    public void BuildCurrentOutfit_WithOnePiece_UsesOnePieceTemplate()
    {
        var currentOutfit = SwapPlanner.BuildCurrentOutfit(
            new List<long> { 50, 36 }, null, new List<OutfitChange>(), CategoryByItemId);

        Assert.Equal(OutfitTemplateValues.OnePiece, currentOutfit.Template);
        Assert.Empty(currentOutfit.AccessoryIds);
    }

    [Fact]
    public void FindItemOfCategory_ReturnsItemOrNull()
    {
        var itemIds = new List<long> { 18, 26, 36 };

        Assert.Equal(26L, SwapPlanner.FindItemOfCategory(itemIds, CategoryByItemId, CategoryValues.Bottom));
        // Kombinde dış giyim yok; aksesuar da ana parçalarda aranmaz.
        Assert.Null(SwapPlanner.FindItemOfCategory(itemIds, CategoryByItemId, CategoryValues.Outer));
        Assert.Null(SwapPlanner.FindItemOfCategory(itemIds, CategoryByItemId, CategoryValues.Accessory));
    }

    [Fact]
    public void ExcludedItemIds_ContainsTargetAndAllOldItemsOfCard_WithoutDuplicates()
    {
        var outfitChanges = new List<OutfitChange>
        {
            CreateOutfitChange(orderNo: 1, oldItemId: 18, newItemId: 19),
            CreateOutfitChange(orderNo: 2, oldItemId: 40, newItemId: 41),
        };

        Assert.Equal(new List<long> { 19, 18, 40 }, SwapPlanner.ExcludedItemIds(19, outfitChanges));
        Assert.Equal(new List<long> { 18 }, SwapPlanner.ExcludedItemIds(18, new List<OutfitChange>()));
    }

    [Fact]
    public void NextOrderNo_IsMaxPlusOne_OrOneWhenEmpty()
    {
        Assert.Equal(1, SwapPlanner.NextOrderNo(new List<OutfitChange>()));
        Assert.Equal(3, SwapPlanner.NextOrderNo(new List<OutfitChange>
        {
            CreateOutfitChange(orderNo: 2, oldItemId: 19, newItemId: 20),
            CreateOutfitChange(orderNo: 1, oldItemId: 18, newItemId: 19),
        }));
    }

    [Fact]
    public void MethodValue_AccessoryIsSharedRule_MainItemFollowsSource()
    {
        Assert.Equal(MethodValues.Rule, SwapPlanner.MethodValue(OutfitSource.Rule, isAccessory: false));
        Assert.Equal(MethodValues.Learned, SwapPlanner.MethodValue(OutfitSource.Learned, isAccessory: false));
        Assert.Equal(MethodValues.Rule, SwapPlanner.MethodValue(OutfitSource.Same, isAccessory: false));
        Assert.Equal(MethodValues.SharedRule, SwapPlanner.MethodValue(OutfitSource.Learned, isAccessory: true));
    }

    private static OutfitSource ResolveOpenSource(Comparison comparison) =>
        ComparisonRules.ResolveOpenSource(comparison, Pending, RuleSelected, LearnedSelected);

    private static Comparison CreateTwoCardComparison(long resultId) =>
        CreateComparison(resultId, rule: new() { 18, 26, 36 }, learned: new() { 19, 26, 36 });

    private static Comparison CreateComparison(long resultId, List<long> rule, List<long> learned) =>
        new()
        {
            Id = 1,
            LeftMethodId = 1,
            ResultId = resultId,
            RuleOutfit = rule,
            LearnedOutfit = learned,
        };

    private static OutfitChange CreateOutfitChange(int orderNo, long oldItemId, long? newItemId) =>
        new()
        {
            ComparisonId = 1,
            OrderNo = orderNo,
            OldItemId = oldItemId,
            NewItemId = newItemId,
        };
}
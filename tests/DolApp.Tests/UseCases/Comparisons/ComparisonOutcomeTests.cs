using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Constants;
using DolApp.Core.Entities;

namespace DolApp.Tests.UseCases.Comparisons;

/// Son kararın hesabı: 9 sonuç, değişiklik var mı, son kombin. Yöntem id'leri: 1 kural, 2 öğrenen, 3 ortak_kural.

public class ComparisonOutcomeTests
{
    private const long RuleMethodId = 1;
    private const long LearnedMethodId = 2;
    private const long SharedRuleMethodId = 3;

    [Theory]
    [InlineData(OutfitSource.Rule, ComparisonOutcome.Liked, false, ResultStatusValues.RuleClean)]
    [InlineData(OutfitSource.Rule, ComparisonOutcome.Liked, true, ResultStatusValues.RuleWithChanges)]
    [InlineData(OutfitSource.Rule, ComparisonOutcome.NotLiked, true, ResultStatusValues.RuleRejected)]
    [InlineData(OutfitSource.Learned, ComparisonOutcome.Liked, false, ResultStatusValues.LearnedClean)]
    [InlineData(OutfitSource.Learned, ComparisonOutcome.Liked, true, ResultStatusValues.LearnedWithChanges)]
    [InlineData(OutfitSource.Learned, ComparisonOutcome.NotLiked, false, ResultStatusValues.LearnedRejected)]
    [InlineData(OutfitSource.Same, ComparisonOutcome.Liked, false, ResultStatusValues.SameClean)]
    [InlineData(OutfitSource.Same, ComparisonOutcome.Liked, true, ResultStatusValues.SameWithChanges)]
    [InlineData(OutfitSource.Same, ComparisonOutcome.NotLiked, false, ResultStatusValues.SameRejected)]
    public void ResultValue_CoversAllNineResults(OutfitSource source, string decision, bool hasMainChange, string expected)
    {
        Assert.Equal(expected, ComparisonOutcome.ResultValue(source, decision, hasMainChange));
    }

    [Fact]
    public void HasMainChange_IgnoresAccessoryChanges()
    {
        var outfitChanges = new List<OutfitChange>
        {
            CreateChange(1, SharedRuleMethodId, oldItemId: 40, newItemId: 41),
            CreateChange(2, SharedRuleMethodId, oldItemId: 41, newItemId: null),
        };

        Assert.False(ComparisonOutcome.HasMainChange(outfitChanges, SharedRuleMethodId));
    }

    [Fact]
    public void HasMainChange_TrueWhenAMainPieceChanged()
    {
        var outfitChanges = new List<OutfitChange>
        {
            CreateChange(1, SharedRuleMethodId, oldItemId: 40, newItemId: 41),
            CreateChange(2, LearnedMethodId, oldItemId: 26, newItemId: 27),
        };

        Assert.True(ComparisonOutcome.HasMainChange(outfitChanges, SharedRuleMethodId));
    }

    [Fact]
    public void OutfitOf_UsesLearnedOutfitOnlyForLearned()
    {
        var comparison = new Comparison
        {
            RuleOutfit = new List<long> { 18, 26, 36 },
            LearnedOutfit = new List<long> { 19, 27, 36 },
        };

        Assert.Equal(new List<long> { 19, 27, 36 }, ComparisonOutcome.OutfitOf(comparison, OutfitSource.Learned));
        Assert.Equal(new List<long> { 18, 26, 36 }, ComparisonOutcome.OutfitOf(comparison, OutfitSource.Rule));
        Assert.Equal(new List<long> { 18, 26, 36 }, ComparisonOutcome.OutfitOf(comparison, OutfitSource.Same));
    }

    [Fact]
    public void BuildFinalOutfit_WithoutChanges_IsOutfitThenAccessories()
    {
        var finalOutfit = ComparisonOutcome.BuildFinalOutfit(
            new List<long> { 18, 26, 36 }, new List<long> { 40 }, new List<OutfitChange>());

        Assert.Equal(new List<long> { 18, 26, 36, 40 }, finalOutfit);
    }

    [Fact]
    public void BuildFinalOutfit_ReplacesPieceInPlace_AndFollowsChainedChanges()
    {
        var outfitChanges = new List<OutfitChange>
        {
            // Sırası karışık verilse de order_no'ya göre uygulanır: 26 → 27 → 28
            CreateChange(2, RuleMethodId, oldItemId: 27, newItemId: 28),
            CreateChange(1, RuleMethodId, oldItemId: 26, newItemId: 27),
        };

        var finalOutfit = ComparisonOutcome.BuildFinalOutfit(new List<long> { 18, 26, 36 }, null, outfitChanges);

        Assert.Equal(new List<long> { 18, 28, 36 }, finalOutfit);
    }

    [Fact]
    public void BuildFinalOutfit_ChangesAndRemovesAccessories()
    {
        var outfitChanges = new List<OutfitChange>
        {
            CreateChange(1, SharedRuleMethodId, oldItemId: 40, newItemId: 42),
            CreateChange(2, SharedRuleMethodId, oldItemId: 41, newItemId: null),
        };

        var finalOutfit = ComparisonOutcome.BuildFinalOutfit(
            new List<long> { 18, 26, 36 }, new List<long> { 40, 41 }, outfitChanges);

        Assert.Equal(new List<long> { 18, 26, 36, 42 }, finalOutfit);
    }

    [Fact]
    public void BuildFinalOutfit_SkipsChangeWhoseOldPieceIsMissing()
    {
        var outfitChanges = new List<OutfitChange> { CreateChange(1, RuleMethodId, oldItemId: 99, newItemId: 27) };

        var finalOutfit = ComparisonOutcome.BuildFinalOutfit(new List<long> { 18, 26, 36 }, null, outfitChanges);

        Assert.Equal(new List<long> { 18, 26, 36 }, finalOutfit);
    }

    private static OutfitChange CreateChange(int orderNo, long methodId, long oldItemId, long? newItemId) => new()
    {
        OrderNo = orderNo,
        MethodId = methodId,
        OldItemId = oldItemId,
        NewItemId = newItemId,
    };
}
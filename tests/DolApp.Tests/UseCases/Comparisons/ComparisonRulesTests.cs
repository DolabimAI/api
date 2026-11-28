using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Entities;

namespace DolApp.Tests.UseCases.Comparisons;

/// Kart kuralları: taraf → yöntem ve kombin, tek kart, oturumda reddedilen kombinler. Yöntem id'leri: 1 kural, 2 öğrenen.

public class ComparisonRulesTests
{
    private const long RuleMethodId = 1;
    private const long LearnedMethodId = 2;
    private const long Pending = 10;
    private const long Neither = 11;

    [Theory]
    [InlineData(RuleMethodId, "left", true)]
    [InlineData(RuleMethodId, "right", false)]
    [InlineData(LearnedMethodId, "left", false)]
    [InlineData(LearnedMethodId, "right", true)]
    public void IsRuleSide_FollowsLeftMethod(long leftMethodId, string side, bool expected)
    {
        var comparison = CreateComparison(1, leftMethodId, Pending, rule: new() { 18, 26, 36 }, learned: new() { 19, 26, 36 });

        Assert.Equal(expected, ComparisonRules.IsRuleSide(comparison, side, RuleMethodId));
    }

    [Fact]
    public void OutfitOfSide_ReturnsTheOutfitShownOnThatSide()
    {
        var comparison = CreateComparison(1, LearnedMethodId, Pending, rule: new() { 18, 26, 36 }, learned: new() { 19, 26, 36 });

        Assert.Equal(new long[] { 19, 26, 36 }, ComparisonRules.OutfitOfSide(comparison, "left", RuleMethodId));
        Assert.Equal(new long[] { 18, 26, 36 }, ComparisonRules.OutfitOfSide(comparison, "right", RuleMethodId));
    }

    [Fact]
    public void IsSingleCard_IgnoresOrder()
    {
        var single = CreateComparison(1, RuleMethodId, Pending, rule: new() { 18, 26, 36 }, learned: new() { 36, 18, 26 });
        var pair = CreateComparison(2, RuleMethodId, Pending, rule: new() { 18, 26, 36 }, learned: new() { 19, 26, 36 });

        Assert.True(ComparisonRules.IsSingleCard(single));
        Assert.False(ComparisonRules.IsSingleCard(pair));
    }

    [Fact]
    public void CollectRejectedOutfits_IncludesEarlierNeitherCardsAndCurrentCard_Once()
    {
        var first = CreateComparison(1, RuleMethodId, Neither, rule: new() { 18, 26, 36 }, learned: new() { 19, 26, 36 });
        var current = CreateComparison(2, RuleMethodId, Pending, rule: new() { 36, 26, 18 }, learned: new() { 20, 27, 37 });

        var rejected = ComparisonRules.CollectRejectedOutfits(new[] { first, current }, Neither, current);

        // 18-26-36 iki kartta da var (farklı sırayla): bir kez sayılır.
        Assert.Equal(3, rejected.Count);
        Assert.Contains(rejected, outfit => outfit.ToHashSet().SetEquals(new long[] { 19, 26, 36 }));
        Assert.Contains(rejected, outfit => outfit.ToHashSet().SetEquals(new long[] { 20, 27, 37 }));
    }

    [Fact]
    public void CollectRejectedOutfits_IgnoresCardsThatAreNotNeither()
    {
        var selected = CreateComparison(1, RuleMethodId, resultId: 12, rule: new() { 21, 28, 37 }, learned: new() { 22, 28, 37 });
        var current = CreateComparison(2, RuleMethodId, Pending, rule: new() { 18, 26, 36 }, learned: new() { 19, 26, 36 });

        var rejected = ComparisonRules.CollectRejectedOutfits(new[] { selected, current }, Neither, current);

        Assert.Equal(2, rejected.Count);
        Assert.DoesNotContain(rejected, outfit => outfit.Contains(21));
    }

    private static Comparison CreateComparison(long id, long leftMethodId, long resultId, List<long> rule, List<long> learned) =>
        new()
        {
            Id = id,
            LeftMethodId = leftMethodId,
            ResultId = resultId,
            RuleOutfit = rule,
            LearnedOutfit = learned,
        };
}
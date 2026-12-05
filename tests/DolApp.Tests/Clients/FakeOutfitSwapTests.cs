using DolApp.Application.Models;
using DolApp.Infrastructure.Clients;
using Microsoft.Extensions.Logging.Abstractions;

namespace DolApp.Tests.Clients;

/// Taklit değiştirmenin (/swap taklidi, C8) davranışı. Rastgelelik olmadığı için beklenen parçalar sabittir.
/// Küçük dolap: üst 1, 2, 3 (3'ün aralığı 20–40), alt 4, ayakkabı 5, aksesuar 6, 7, 8. Hissedilen sıcaklık 9.4.
/// Kombin: [1, 4, 5], aksesuar [6].

public class FakeOutfitSwapTests
{
    private readonly FakeOutfitRecommender _fakeOutfitRecommender = new(NullLogger<FakeOutfitRecommender>.Instance);

    [Fact]
    public async Task SwapAsync_ForMainItem_ReturnsFirstItemOfCategoryNotInOutfit()
    {
        var result = await _fakeOutfitRecommender.SwapAsync(
            CreateRequest(targetCategory: "ust", excludedItemIds: new List<long> { 1 }), CancellationToken.None);

        Assert.True(result.HasAlternative);
        Assert.Equal(2L, result.NewItemId);
    }

    [Fact]
    public async Task SwapAsync_ForMainItem_SkipsExcludedAndOutOfTemperatureItems()
    {
        // 2 daha önce reddedildi; 3'ün sıcaklık aralığı (20–40) 9.4'ü kapsamıyor → uygun parça yok.
        var result = await _fakeOutfitRecommender.SwapAsync(
            CreateRequest(targetCategory: "ust", excludedItemIds: new List<long> { 1, 2 }), CancellationToken.None);

        Assert.False(result.HasAlternative);
        Assert.Null(result.NewItemId);
    }

    [Fact]
    public async Task SwapAsync_ForAccessory_ReturnsNextAccessoryNotInOutfitOrExcluded()
    {
        var result = await _fakeOutfitRecommender.SwapAsync(
            CreateRequest(targetAccessoryId: 6, excludedItemIds: new List<long> { 6, 7 }), CancellationToken.None);

        Assert.True(result.HasAlternative);
        Assert.Equal(8L, result.NewItemId);
    }

    [Fact]
    public async Task SwapAsync_ForAccessory_WhenAllAccessoriesUsed_ReturnsNoAlternative()
    {
        var result = await _fakeOutfitRecommender.SwapAsync(
            CreateRequest(targetAccessoryId: 6, excludedItemIds: new List<long> { 6, 7, 8 }), CancellationToken.None);

        Assert.False(result.HasAlternative);
    }

    [Fact]
    public async Task SwapAsync_RepeatedOnSameCard_ReturnsDifferentAccessoriesUntilNoAlternative()
    {
        // T-26'nın taklitteki karşılığı: her değiştirmede C# eski parçayı dışlananlara ekler, kombini günceller.
        var request = CreateRequest(targetAccessoryId: 6, excludedItemIds: new List<long> { 6 });
        var returnedItemIds = new List<long>();

        while (true)
        {
            var result = await _fakeOutfitRecommender.SwapAsync(request, CancellationToken.None);
            if (!result.HasAlternative)
                break;

            var newItemId = result.NewItemId!.Value;
            returnedItemIds.Add(newItemId);
            request.CurrentOutfit.AccessoryIds = new List<long> { newItemId };
            request.TargetAccessoryId = newItemId;
            request.ExcludedItemIds.Add(newItemId);
        }

        Assert.Equal(new List<long> { 7, 8 }, returnedItemIds);
    }

    private static OutfitSwapRequest CreateRequest(
        List<long> excludedItemIds, string? targetCategory = null, long? targetAccessoryId = null) =>
        new()
        {
            UserId = Guid.NewGuid(),
            Method = targetAccessoryId is null ? "kural" : "ortak_kural",
            Context = new RecommendationContext
            {
                FeelsLikeTemp = 9.4m,
                WeatherCondition = "kapali",
                TimeOfDay = "aksam",
                IsDaytime = false,
                EventStyle = "gunluk",
                WantsAccessories = true,
            },
            CurrentOutfit = new SwapCurrentOutfit
            {
                Template = "ust_alt",
                ItemIds = new List<long> { 1, 4, 5 },
                AccessoryIds = new List<long> { 6 },
            },
            TargetCategory = targetCategory,
            TargetAccessoryId = targetAccessoryId,
            ExcludedItemIds = excludedItemIds,
            Wardrobe = new List<RecommendationItem>
            {
                CreateItem(1, "ust", -20, 40),
                CreateItem(2, "ust", -20, 40),
                CreateItem(3, "ust", 20, 40),
                CreateItem(4, "alt", -20, 40),
                CreateItem(5, "ayakkabi", -20, 40),
                CreateItem(6, "aksesuar", -30, 50),
                CreateItem(7, "aksesuar", -30, 50),
                CreateItem(8, "aksesuar", -30, 50),
            },
        };

    private static RecommendationItem CreateItem(long id, string category, int minTemp, int maxTemp) =>
        new()
        {
            Id = id,
            Subtype = "test",
            Category = category,
            Color = "siyah",
            Tone = "koyu",
            Styles = new List<string> { "gunluk" },
            MinTemp = minTemp,
            MaxTemp = maxTemp,
            Status = "onayli",
        };
}
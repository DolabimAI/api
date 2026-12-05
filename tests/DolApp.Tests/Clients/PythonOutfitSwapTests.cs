using System.Net;
using System.Text.Json;
using DolApp.Application.Models;
using DolApp.Core.Errors;
using DolApp.Infrastructure.Clients;
using DolApp.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace DolApp.Tests.Clients;

/// Python /swap istemcisinin istek biçimi ve sözleşmedeki hata eşleştirmesi (contracts/python-api.md, 7. bölüm; C8).
/// Gerçek Python'a gidilmez: cevaplar StubHttpMessageHandler'dan gelir.

public class PythonOutfitSwapTests
{
    private static readonly Guid TestUserId = Guid.Parse("178eaf32-7cf1-4399-8957-6532e4c7fc91");

    /// contracts/examples/swap-response.json ile aynı.
    private const string OkResponse = """{ "status": "ok", "newItemId": 6 }""";

    private readonly StubHttpMessageHandler _stubHttpMessageHandler = new();

    [Fact]
    public async Task SwapAsync_WhenPythonReturnsOk_MapsNewItemId()
    {
        _stubHttpMessageHandler.ResponseBody = OkResponse;

        var result = await SwapAsync(CreateMainItemRequest());

        Assert.True(result.HasAlternative);
        Assert.Equal(6L, result.NewItemId);
    }

    [Fact]
    public async Task SwapAsync_WhenNoAlternative_ReturnsHasAlternativeFalse()
    {
        // "Uygun parça yok" bir hata değil (contracts/examples/swap-response-no-alternative.json).
        _stubHttpMessageHandler.ResponseBody = """{ "status": "no_alternative" }""";

        var result = await SwapAsync(CreateMainItemRequest());

        Assert.False(result.HasAlternative);
        Assert.Null(result.NewItemId);
    }

    [Fact]
    public async Task SwapAsync_ForMainItem_SendsContractJsonToSwapEndpoint()
    {
        // Python bilinmeyen alanı reddeder (422): alan adları ve sırası sözleşmeyle aynı olmalı;
        // ana parça değişiminde targetAccessoryId alanı null olarak gider.
        _stubHttpMessageHandler.ResponseBody = OkResponse;

        await SwapAsync(CreateMainItemRequest());

        Assert.Equal("/swap", _stubHttpMessageHandler.LastRequest!.RequestUri!.AbsolutePath);
        using var json = JsonDocument.Parse(_stubHttpMessageHandler.LastRequestBody!);
        var root = json.RootElement;

        Assert.Equal(
            new[] { "userId", "method", "context", "currentOutfit", "targetCategory", "targetAccessoryId",
                    "excludedItemIds", "wardrobe", "history" },
            PropertyNames(root));
        Assert.Equal(TestUserId.ToString(), root.GetProperty("userId").GetString());
        Assert.Equal("kural", root.GetProperty("method").GetString());
        Assert.Equal(new[] { "template", "itemIds", "accessoryIds" }, PropertyNames(root.GetProperty("currentOutfit")));
        Assert.Equal("ust", root.GetProperty("targetCategory").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("targetAccessoryId").ValueKind);
        Assert.Equal(5, root.GetProperty("excludedItemIds")[0].GetInt64());
        Assert.Equal(0, root.GetProperty("history").GetArrayLength());
    }

    [Fact]
    public async Task SwapAsync_ForAccessory_SendsNullTargetCategoryAndAccessoryId()
    {
        _stubHttpMessageHandler.ResponseBody = """{ "status": "ok", "newItemId": 35 }""";

        await SwapAsync(CreateAccessoryRequest());

        using var json = JsonDocument.Parse(_stubHttpMessageHandler.LastRequestBody!);
        var root = json.RootElement;

        Assert.Equal("ortak_kural", root.GetProperty("method").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("targetCategory").ValueKind);
        Assert.Equal(34, root.GetProperty("targetAccessoryId").GetInt64());
    }

    [Fact]
    public async Task SwapAsync_WhenPythonReturns422InvalidRequest_Throws502()
    {
        // 422, C#'ın isteğinin sözleşmeye uymadığı anlamına gelir (örneğin kombinde dolapta olmayan parça): kullanıcıya 502.
        _stubHttpMessageHandler.ResponseStatusCode = HttpStatusCode.UnprocessableEntity;
        _stubHttpMessageHandler.ResponseBody =
            """{ "code": "invalid_request", "message": "currentOutfit parçaları wardrobe'da yok: [99]" }""";

        await AssertRecommendationFailedAsync();
    }

    [Fact]
    public async Task SwapAsync_WhenPythonReturns500_Throws502()
    {
        _stubHttpMessageHandler.ResponseStatusCode = HttpStatusCode.InternalServerError;
        _stubHttpMessageHandler.ResponseBody = """{ "code": "internal_error", "message": "..." }""";

        await AssertRecommendationFailedAsync();
    }

    [Fact]
    public async Task SwapAsync_WhenPythonIsDown_Throws502()
    {
        _stubHttpMessageHandler.ExceptionToThrow = new HttpRequestException("Connection refused");

        await AssertRecommendationFailedAsync();
    }

    [Fact]
    public async Task SwapAsync_WhenTimeoutExpires_Throws502()
    {
        // HttpClient 30 sn aşımını TaskCanceledException olarak fırlatır.
        _stubHttpMessageHandler.ExceptionToThrow = new TaskCanceledException("Timeout");

        await AssertRecommendationFailedAsync();
    }

    [Fact]
    public async Task SwapAsync_WhenOkResponseMissesNewItemId_Throws502()
    {
        _stubHttpMessageHandler.ResponseBody = """{ "status": "ok" }""";

        await AssertRecommendationFailedAsync();
    }

    [Fact]
    public async Task SwapAsync_WhenResponseIsNotJson_Throws502()
    {
        _stubHttpMessageHandler.ResponseBody = "Internal Server Error";

        await AssertRecommendationFailedAsync();
    }

    private async Task AssertRecommendationFailedAsync()
    {
        var appException = await Assert.ThrowsAsync<AppException>(() => SwapAsync(CreateMainItemRequest()));

        Assert.Equal(502, appException.StatusCode);
        Assert.Equal(ErrorCodes.RecommendationFailed, appException.Code);
    }

    private async Task<OutfitSwapResult> SwapAsync(OutfitSwapRequest request)
    {
        var httpClient = new HttpClient(_stubHttpMessageHandler) { BaseAddress = new Uri("http://python.test/") };
        var pythonOutfitRecommender = new PythonOutfitRecommender(
            httpClient,
            new PythonOptions { BaseUrl = "http://python.test" },
            NullLogger<PythonOutfitRecommender>.Instance);

        return await pythonOutfitRecommender.SwapAsync(request, CancellationToken.None);
    }

    /// Sözleşme örneğindeki gibi: üst (1) değişiyor, kazak (5) daha önce reddedilmiş.
    private static OutfitSwapRequest CreateMainItemRequest() =>
        new()
        {
            UserId = TestUserId,
            Method = "kural",
            Context = CreateContext(),
            CurrentOutfit = new SwapCurrentOutfit
            {
                Template = "ust_alt",
                ItemIds = new List<long> { 1, 10, 17, 24 },
                AccessoryIds = new List<long> { 34 },
            },
            TargetCategory = "ust",
            TargetAccessoryId = null,
            ExcludedItemIds = new List<long> { 5 },
            Wardrobe = new List<RecommendationItem> { CreateItem(1, "ust"), CreateItem(34, "aksesuar") },
        };

    private static OutfitSwapRequest CreateAccessoryRequest()
    {
        var request = CreateMainItemRequest();
        request.Method = "ortak_kural";
        request.TargetCategory = null;
        request.TargetAccessoryId = 34;
        request.ExcludedItemIds = new List<long> { 34 };
        return request;
    }

    private static RecommendationContext CreateContext() =>
        new()
        {
            FeelsLikeTemp = 9.4m,
            WeatherCondition = "yagmurlu",
            TimeOfDay = "aksam",
            IsDaytime = false,
            EventStyle = "gunluk",
            WantsAccessories = true,
        };

    private static RecommendationItem CreateItem(long id, string category) =>
        new()
        {
            Id = id,
            Subtype = "test",
            Category = category,
            Color = "siyah",
            Tone = "koyu",
            Styles = new List<string> { "gunluk" },
            MinTemp = -20,
            MaxTemp = 40,
            Status = "onayli",
        };

    private static string[] PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(property => property.Name).ToArray();
}
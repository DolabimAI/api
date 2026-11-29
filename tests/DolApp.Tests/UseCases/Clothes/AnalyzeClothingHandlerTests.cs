using DolApp.Application.Options;
using DolApp.Application.UseCases.Clothes.AnalyzeClothing;
using DolApp.Core.Entities;
using DolApp.Tests.Fakes;

namespace DolApp.Tests.UseCases.Clothes;

/// T-13: Yeni fotoğraf yüklenince dolapta kalmış eski taslaklar görselleriyle birlikte silinir, sonra yeni taslak yazılır.
/// Onaylı parçalara dokunulmaz.

public class AnalyzeClothingHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const long WardrobeId = 7;

    // Geçerli bir PNG'nin ilk baytları (ImageFileRules imzaya bakar) + birkaç bayt.
    private static readonly byte[] PngBytes =
        { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52 };

    private readonly FakeWardrobeRepository _fakeWardrobeRepository = new() { WardrobeId = WardrobeId };
    private readonly FakeClothingRepository _fakeClothingRepository = new();
    private readonly FakeLookupRepository _fakeLookupRepository = new();
    private readonly FakeImageStorage _fakeImageStorage = new();
    private readonly StubClothingAnalyzer _stubClothingAnalyzer = new();

    [Fact]
    public async Task Handle_DeletesOldDraftsWithImages_ThenWritesNewDraft()
    {
        var oldDraft1 = new Clothe { Id = 60, WardrobeId = WardrobeId, StatusId = FakeLookupRepository.DraftStatusId, ImagePath = $"{UserId}/eski1.webp" };
        var oldDraft2 = new Clothe { Id = 61, WardrobeId = WardrobeId, StatusId = FakeLookupRepository.DraftStatusId, ImagePath = $"{UserId}/eski2.webp" };
        var approved = new Clothe { Id = 62, WardrobeId = WardrobeId, StatusId = FakeLookupRepository.ApprovedStatusId, ImagePath = $"{UserId}/onayli.webp" };
        _fakeClothingRepository.Clothes.AddRange(new[] { oldDraft1, oldDraft2, approved });

        var handler = new AnalyzeClothingHandler(
            new FakeCurrentUser(UserId), _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository,
            _stubClothingAnalyzer, _fakeImageStorage, new ModelOptions());

        using var imageStream = new MemoryStream(PngBytes);
        var response = await handler.Handle(new AnalyzeClothingRequest
        {
            ImageStream = imageStream,
            FileName = "foto.png",
            FileLength = PngBytes.Length,
        }, CancellationToken.None);

        // Eski taslaklar: önce görselleri, sonra satırları silindi. Onaylı parça yerinde.
        Assert.Equal(new[] { $"{UserId}/eski1.webp", $"{UserId}/eski2.webp" }, _fakeImageStorage.DeletedPaths);
        Assert.Equal(new[] { oldDraft1, oldDraft2 }, _fakeClothingRepository.DeletedClothes);
        Assert.Equal(new[] { approved }, _fakeClothingRepository.Clothes);

        // Yeni taslak (güven 0,90 ≥ 0,40: tür dolu) ve tahmini yazıldı.
        var (newDraft, modelPrediction) = Assert.Single(_fakeClothingRepository.AddedClothes);
        Assert.Equal(FakeLookupRepository.DraftStatusId, newDraft.StatusId);
        Assert.Equal(FakeLookupRepository.Gomlek, newDraft.SubtypeId);
        Assert.Equal("kullanici/yeni.webp", newDraft.ImagePath);
        Assert.Equal(FakeLookupRepository.Gomlek, modelPrediction.SubtypeId);
        Assert.Equal(1, _stubClothingAnalyzer.CallCount);
        Assert.Equal("https://depo.test/kullanici/yeni.webp", response.ImageUrl);
    }
}
using DolApp.Application.UseCases.Clothes.DeleteDraft;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using DolApp.Tests.Fakes;

namespace DolApp.Tests.UseCases.Clothes;

/// T-12 (API ve veritabanı kısmı): "Yeniden çek" ya da kaydetmeden çıkışta taslak, görseliyle birlikte silinir.
/// Onaylı parça bu uçla silinemez (409 not_a_draft); onaylı parça DELETE /api/clothes/{id} ile "silindi" olur.

public class DeleteDraftHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const long WardrobeId = 7;

    private readonly FakeWardrobeRepository _fakeWardrobeRepository = new() { WardrobeId = WardrobeId };
    private readonly FakeClothingRepository _fakeClothingRepository = new();
    private readonly FakeLookupRepository _fakeLookupRepository = new();
    private readonly FakeImageStorage _fakeImageStorage = new();

    [Fact]
    public async Task Handle_Draft_DeletesImageAndRow()
    {
        var draft = new Clothe { Id = 20, WardrobeId = WardrobeId, StatusId = FakeLookupRepository.DraftStatusId, ImagePath = $"{UserId}/taslak.webp" };
        _fakeClothingRepository.Clothes.Add(draft);

        await CreateHandler().Handle(new DeleteDraftRequest { ClothingId = 20 }, CancellationToken.None);

        Assert.Equal(new[] { $"{UserId}/taslak.webp" }, _fakeImageStorage.DeletedPaths);
        Assert.Equal(new[] { draft }, _fakeClothingRepository.DeletedClothes);
        Assert.Empty(_fakeClothingRepository.Clothes);
    }

    [Fact]
    public async Task Handle_ApprovedClothing_Returns409_AndDeletesNothing()
    {
        _fakeClothingRepository.Clothes.Add(new Clothe { Id = 21, WardrobeId = WardrobeId, StatusId = FakeLookupRepository.ApprovedStatusId, ImagePath = $"{UserId}/onayli.webp" });

        var appException = await Assert.ThrowsAsync<AppException>(
            () => CreateHandler().Handle(new DeleteDraftRequest { ClothingId = 21 }, CancellationToken.None));

        Assert.Equal(409, appException.StatusCode);
        Assert.Equal(ErrorCodes.NotADraft, appException.Code);
        Assert.Empty(_fakeImageStorage.DeletedPaths);
        Assert.Empty(_fakeClothingRepository.DeletedClothes);
    }

    private DeleteDraftHandler CreateHandler() => new(
        new FakeCurrentUser(UserId), _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository, _fakeImageStorage);
}
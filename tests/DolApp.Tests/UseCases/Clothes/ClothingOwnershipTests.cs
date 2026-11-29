using DolApp.Application.UseCases.Clothes.ApproveClothing;
using DolApp.Application.UseCases.Clothes.DeleteClothing;
using DolApp.Application.UseCases.Clothes.DeleteDraft;
using DolApp.Application.UseCases.Clothes.GetClothingById;
using DolApp.Application.UseCases.Clothes.UpdateClothing;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using DolApp.Tests.Fakes;

namespace DolApp.Tests.UseCases.Clothes;

/// T-17: Başka bir kullanıcının parçası (ya da olmayan parça) parça uçlarının hepsinde 404 not_found döner ve parçaya
/// dokunulmaz. Kullanıcının dolabı 7; başka kullanıcının dolabı 99'daki parça 50 (onaylı) ve 51 (taslak).
/// 2. haftada Swagger'da ikinci hesapla doğrulanmıştı; bu testler aynı kuralı otomatik denetler.

public class ClothingOwnershipTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const long OtherApprovedClothingId = 50;
    private const long OtherDraftClothingId = 51;

    private readonly FakeWardrobeRepository _fakeWardrobeRepository = new() { WardrobeId = 7 };
    private readonly FakeClothingRepository _fakeClothingRepository = new();
    private readonly FakeLookupRepository _fakeLookupRepository = new();
    private readonly FakeImageStorage _fakeImageStorage = new();
    private readonly FakeDateTimeProvider _fakeDateTimeProvider = new();
    private readonly FakeCurrentUser _fakeCurrentUser = new(UserId);

    public ClothingOwnershipTests()
    {
        _fakeClothingRepository.Clothes.Add(new Clothe
        {
            Id = OtherApprovedClothingId,
            WardrobeId = 99,
            StatusId = FakeLookupRepository.ApprovedStatusId,
            ImagePath = "baska/a.webp",
            SubtypeId = FakeLookupRepository.Gomlek,
            CategoryId = 1,
            MainColorId = FakeLookupRepository.Beyaz,
            ToneId = FakeLookupRepository.Acik,
            ThicknessId = FakeLookupRepository.Ince,
        });
        _fakeClothingRepository.Clothes.Add(new Clothe
        {
            Id = OtherDraftClothingId,
            WardrobeId = 99,
            StatusId = FakeLookupRepository.DraftStatusId,
            ImagePath = "baska/b.webp",
            ModelPrediction = new ModelPrediction { SubtypeId = FakeLookupRepository.Gomlek, MainColorId = FakeLookupRepository.Beyaz, ToneId = FakeLookupRepository.Acik },
        });
    }

    [Fact]
    public async Task GetClothingById_OtherUsersClothing_Returns404()
    {
        var handler = new GetClothingByIdHandler(_fakeCurrentUser, _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository, _fakeImageStorage);

        await AssertNotFound(() => handler.Handle(new GetClothingByIdRequest { ClothingId = OtherApprovedClothingId }, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateClothing_OtherUsersClothing_Returns404_AndChangesNothing()
    {
        var handler = new UpdateClothingHandler(_fakeCurrentUser, _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository, _fakeImageStorage);

        await AssertNotFound(() => handler.Handle(
            new UpdateClothingRequest { ClothingId = OtherApprovedClothingId, SubtypeId = FakeLookupRepository.Bluz }, CancellationToken.None));

        Assert.Equal(FakeLookupRepository.Gomlek, _fakeClothingRepository.Clothes[0].SubtypeId);
        Assert.Equal(0, _fakeClothingRepository.SaveChangesCount);
    }

    [Fact]
    public async Task DeleteClothing_OtherUsersClothing_Returns404_AndChangesNothing()
    {
        var handler = new DeleteClothingHandler(_fakeCurrentUser, _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository, _fakeDateTimeProvider);

        await AssertNotFound(() => handler.Handle(new DeleteClothingRequest { ClothingId = OtherApprovedClothingId }, CancellationToken.None));

        Assert.Equal(FakeLookupRepository.ApprovedStatusId, _fakeClothingRepository.Clothes[0].StatusId);
        Assert.Equal(0, _fakeClothingRepository.SaveChangesCount);
    }

    [Fact]
    public async Task ApproveClothing_OtherUsersDraft_Returns404_AndChangesNothing()
    {
        var handler = new ApproveClothingHandler(_fakeCurrentUser, _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository, _fakeImageStorage, _fakeDateTimeProvider);

        await AssertNotFound(() => handler.Handle(new ApproveClothingRequest
        {
            ClothingId = OtherDraftClothingId,
            SubtypeId = FakeLookupRepository.Gomlek,
            MainColorId = FakeLookupRepository.Beyaz,
            ToneId = FakeLookupRepository.Acik,
        }, CancellationToken.None));

        Assert.Equal(FakeLookupRepository.DraftStatusId, _fakeClothingRepository.Clothes[1].StatusId);
        Assert.Equal(0, _fakeClothingRepository.SaveChangesCount);
    }

    [Fact]
    public async Task DeleteDraft_OtherUsersDraft_Returns404_AndDeletesNothing()
    {
        var handler = new DeleteDraftHandler(_fakeCurrentUser, _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository, _fakeImageStorage);

        await AssertNotFound(() => handler.Handle(new DeleteDraftRequest { ClothingId = OtherDraftClothingId }, CancellationToken.None));

        Assert.Empty(_fakeImageStorage.DeletedPaths);
        Assert.Empty(_fakeClothingRepository.DeletedClothes);
    }

    private static async Task AssertNotFound(Func<Task> action)
    {
        var appException = await Assert.ThrowsAsync<AppException>(action);
        Assert.Equal(404, appException.StatusCode);
        Assert.Equal(ErrorCodes.NotFound, appException.Code);
    }
}
using DolApp.Application.UseCases.Clothes.UpdateClothing;
using DolApp.Core.Entities;
using DolApp.Tests.Fakes;

namespace DolApp.Tests.UseCases.Clothes;

/// T-18: Onaylı parçanın alt türü değişince kategori ve sıcaklık aralığı yeni türden alınır; değişiklik label_changes'e
/// "sonradan" aşamasıyla yazılır. Gönderilmeyen alanlar değişmez. Parça: gömlek (üst, 10–30 °C), beyaz, açık.

public class UpdateClothingHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const long WardrobeId = 7;
    private const long ClothingId = 40;

    private readonly FakeWardrobeRepository _fakeWardrobeRepository = new() { WardrobeId = WardrobeId };
    private readonly FakeClothingRepository _fakeClothingRepository = new();
    private readonly FakeLookupRepository _fakeLookupRepository = new();
    private readonly FakeImageStorage _fakeImageStorage = new();
    private readonly Clothe _clothe;

    public UpdateClothingHandlerTests()
    {
        _clothe = new Clothe
        {
            Id = ClothingId,
            WardrobeId = WardrobeId,
            StatusId = FakeLookupRepository.ApprovedStatusId,
            ImagePath = $"{UserId}/g.webp",
            SubtypeId = FakeLookupRepository.Gomlek,
            CategoryId = 1,
            MinTemp = 10,
            MaxTemp = 30,
            MainColorId = FakeLookupRepository.Beyaz,
            ToneId = FakeLookupRepository.Acik,
            IsPatterned = false,
            StyleIds = new List<long> { 1, 2 },
            SeasonIds = new List<long> { 1, 3 },
            ThicknessId = FakeLookupRepository.Ince,
        };
        _fakeClothingRepository.Clothes.Add(_clothe);
    }

    [Fact]
    public async Task Handle_SubtypeChanged_TakesCategoryAndTempFromNewSubtype_AndWritesLaterLabelChange()
    {
        var response = await CreateHandler().Handle(
            new UpdateClothingRequest { ClothingId = ClothingId, SubtypeId = FakeLookupRepository.Ceket }, CancellationToken.None);

        Assert.Equal(FakeLookupRepository.Ceket, _clothe.SubtypeId);
        Assert.Equal(4, _clothe.CategoryId);   // dış giyim
        Assert.Equal(-5, _clothe.MinTemp);
        Assert.Equal(15, _clothe.MaxTemp);
        Assert.Equal(4, response.CategoryId);

        // Yalnızca alt tür değişti; diğer alanlar (tarz, mevsim, kalınlık dahil) parçanın değerinde kaldı.
        var labelChange = Assert.Single(_clothe.LabelChanges);
        Assert.Equal(1, labelChange.FieldId);   // alt_tur
        Assert.Equal("gomlek", labelChange.OldValue);
        Assert.Equal("ceket", labelChange.NewValue);
        Assert.Equal(FakeLookupRepository.LaterStageId, labelChange.StageId);   // sonradan
        Assert.Equal(new List<long> { 1, 2 }, _clothe.StyleIds);
        Assert.Equal(FakeLookupRepository.Ince, _clothe.ThicknessId);
        Assert.Equal(1, _fakeClothingRepository.SaveChangesCount);
    }

    [Fact]
    public async Task Handle_OnlyColorChanged_KeepsCategoryAndTemp()
    {
        await CreateHandler().Handle(
            new UpdateClothingRequest { ClothingId = ClothingId, MainColorId = FakeLookupRepository.Mavi }, CancellationToken.None);

        Assert.Equal(FakeLookupRepository.Mavi, _clothe.MainColorId);
        Assert.Equal(1, _clothe.CategoryId);
        Assert.Equal(10, _clothe.MinTemp);
        Assert.Equal(30, _clothe.MaxTemp);

        var labelChange = Assert.Single(_clothe.LabelChanges);
        Assert.Equal(2, labelChange.FieldId);   // ana_renk
        Assert.Equal("beyaz", labelChange.OldValue);
        Assert.Equal("mavi", labelChange.NewValue);
        Assert.Equal(FakeLookupRepository.LaterStageId, labelChange.StageId);
    }

    private UpdateClothingHandler CreateHandler() => new(
        new FakeCurrentUser(UserId), _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository, _fakeImageStorage);
}
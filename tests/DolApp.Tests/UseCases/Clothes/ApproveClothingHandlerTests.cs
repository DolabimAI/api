using DolApp.Application.UseCases.Clothes.ApproveClothing;
using DolApp.Core.Entities;
using DolApp.Tests.Fakes;

namespace DolApp.Tests.UseCases.Clothes;

/// T-11: Onayda kullanıcının düzelttiği her etiket label_changes'e "onay" aşamasıyla yazılır (eski değer modelin
/// tahmini, yeni değer kaydedilen); düzeltilmeyen alan yazılmaz. Kategori ve sıcaklık aralığı son seçilen türden gelir.
/// Model tahmini: gömlek, beyaz, açık, desensiz.

public class ApproveClothingHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const long WardrobeId = 7;
    private const long DraftId = 30;

    private readonly FakeWardrobeRepository _fakeWardrobeRepository = new() { WardrobeId = WardrobeId };
    private readonly FakeClothingRepository _fakeClothingRepository = new();
    private readonly FakeLookupRepository _fakeLookupRepository = new();
    private readonly FakeImageStorage _fakeImageStorage = new();
    private readonly FakeDateTimeProvider _fakeDateTimeProvider = new();
    private readonly Clothe _draft;

    public ApproveClothingHandlerTests()
    {
        _draft = new Clothe
        {
            Id = DraftId,
            WardrobeId = WardrobeId,
            StatusId = FakeLookupRepository.DraftStatusId,
            ImagePath = $"{UserId}/t.webp",
            ModelPrediction = new ModelPrediction
            {
                SubtypeId = FakeLookupRepository.Gomlek,
                MainColorId = FakeLookupRepository.Beyaz,
                ToneId = FakeLookupRepository.Acik,
                IsPatterned = false,
            },
        };
        _fakeClothingRepository.Clothes.Add(_draft);
    }

    [Fact]
    public async Task Handle_SubtypeCorrected_WritesOneApprovalLabelChange_AndTakesCategoryAndTempFromNewSubtype()
    {
        // Gömlek → bluz düzeltildi; renk, ton, desen tahminle aynı; tarz, mevsim, kalınlık gönderilmedi (bluzun varsayılanı).
        await CreateHandler().Handle(new ApproveClothingRequest
        {
            ClothingId = DraftId,
            SubtypeId = FakeLookupRepository.Bluz,
            MainColorId = FakeLookupRepository.Beyaz,
            ToneId = FakeLookupRepository.Acik,
            IsPatterned = false,
        }, CancellationToken.None);

        var labelChange = Assert.Single(_draft.LabelChanges);
        Assert.Equal(1, labelChange.FieldId);                                   // alt_tur
        Assert.Equal("gomlek", labelChange.OldValue);
        Assert.Equal("bluz", labelChange.NewValue);
        Assert.Equal(FakeLookupRepository.ApprovalStageId, labelChange.StageId);  // onay

        Assert.Equal(FakeLookupRepository.ApprovedStatusId, _draft.StatusId);
        Assert.Equal(FakeLookupRepository.Bluz, _draft.SubtypeId);
        Assert.Equal(1, _draft.CategoryId);
        Assert.Equal(12, _draft.MinTemp);
        Assert.Equal(32, _draft.MaxTemp);
        Assert.Equal(new List<long> { 1 }, _draft.StyleIds);
        Assert.Equal(new List<long> { 2 }, _draft.SeasonIds);
        Assert.Equal(_fakeDateTimeProvider.UtcNow, _draft.ApprovedAt);
        Assert.Equal(1, _fakeClothingRepository.SaveChangesCount);
    }

    [Fact]
    public async Task Handle_NothingCorrected_WritesNoLabelChange()
    {
        // Tahminle aynı değerler; tarz sırası farklı gönderildi ([2, 1]): sıra farkı değişiklik sayılmaz.
        await CreateHandler().Handle(new ApproveClothingRequest
        {
            ClothingId = DraftId,
            SubtypeId = FakeLookupRepository.Gomlek,
            MainColorId = FakeLookupRepository.Beyaz,
            ToneId = FakeLookupRepository.Acik,
            IsPatterned = false,
            StyleIds = new List<long> { 2, 1 },
        }, CancellationToken.None);

        Assert.Empty(_draft.LabelChanges);
        Assert.Equal(FakeLookupRepository.ApprovedStatusId, _draft.StatusId);
        Assert.Equal(new List<long> { 1, 2 }, _draft.StyleIds);
    }

    private ApproveClothingHandler CreateHandler() => new(
        new FakeCurrentUser(UserId), _fakeWardrobeRepository, _fakeClothingRepository, _fakeLookupRepository,
        _fakeImageStorage, _fakeDateTimeProvider);
}
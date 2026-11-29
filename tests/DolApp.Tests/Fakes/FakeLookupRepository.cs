using DolApp.Application.Interfaces;
using DolApp.Core.Constants;
using DolApp.Core.Entities;

namespace DolApp.Tests.Fakes;

/// ILookupRepository'nin test için sahte hali: seed'deki listelerin küçük bir kopyası (id'ler testler için seçildi,
/// seed'deki id'lerle aynı olmak zorunda değil; kodlar seed'le aynı). C3 testlerinin kullanmadığı listeler hata verir.
///   Alt türler: gömlek (3, üst), bluz (4, üst), ceket (9, dış giyim).
///   Renk: beyaz 11, mavi 12 · Ton: açık 1, koyu 2 · Tarz: günlük 1, iş 2 · Mevsim: 1–4 · Kalınlık: ince 1, kalın 2.
///   Durum: taslak 1, onaylı 2, silindi 3 · Etiket alanları 1–7 · Aşama: onay 1, sonradan 2.

public class FakeLookupRepository : ILookupRepository
{
    public const long Gomlek = 3, Bluz = 4, Ceket = 9;
    public const long Beyaz = 11, Mavi = 12;
    public const long Acik = 1, Koyu = 2;
    public const long Ince = 1, Kalin = 2;
    public const long DraftStatusId = 1, ApprovedStatusId = 2, DeletedStatusId = 3;
    public const long ApprovalStageId = 1, LaterStageId = 2;

    private static readonly Category Top = new() { Id = 1, Value = CategoryValues.Top, DisplayName = "Üst" };
    private static readonly Category Bottom = new() { Id = 2, Value = CategoryValues.Bottom, DisplayName = "Alt" };
    private static readonly Category Outer = new() { Id = 4, Value = CategoryValues.Outer, DisplayName = "Dış giyim" };

    public Task<List<Category>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new List<Category> { Top, Bottom, Outer });

    public Task<List<Subtype>> GetSubtypesAsync(CancellationToken cancellationToken) => Task.FromResult(new List<Subtype>
    {
        new() { Id = Gomlek, Value = "gomlek", DisplayName = "Gömlek", CategoryId = Top.Id, DefaultStyleIds = new() { 1, 2 },
                DefaultSeasonIds = new() { 1, 3 }, DefaultThicknessId = Ince, MinTemp = 10, MaxTemp = 30 },
        new() { Id = Bluz, Value = "bluz", DisplayName = "Bluz", CategoryId = Top.Id, DefaultStyleIds = new() { 1 },
                DefaultSeasonIds = new() { 2 }, DefaultThicknessId = Ince, MinTemp = 12, MaxTemp = 32 },
        new() { Id = Ceket, Value = "ceket", DisplayName = "Ceket", CategoryId = Outer.Id, DefaultStyleIds = new() { 2 },
                DefaultSeasonIds = new() { 3, 4 }, DefaultThicknessId = Kalin, MinTemp = -5, MaxTemp = 15 },
    });

    public Task<List<Color>> GetColorsAsync(CancellationToken cancellationToken) => Task.FromResult(new List<Color>
    {
        new() { Id = Beyaz, Value = "beyaz", DisplayName = "Beyaz" },
        new() { Id = Mavi, Value = "mavi", DisplayName = "Mavi" },
    });

    public Task<List<Tone>> GetTonesAsync(CancellationToken cancellationToken) => Task.FromResult(new List<Tone>
    {
        new() { Id = Acik, Value = "acik", DisplayName = "Açık" },
        new() { Id = Koyu, Value = "koyu", DisplayName = "Koyu" },
    });

    public Task<List<Style>> GetStylesAsync(CancellationToken cancellationToken) => Task.FromResult(new List<Style>
    {
        new() { Id = 1, Value = "gunluk", DisplayName = "Günlük" },
        new() { Id = 2, Value = "is", DisplayName = "İş" },
    });

    public Task<List<Season>> GetSeasonsAsync(CancellationToken cancellationToken) => Task.FromResult(new List<Season>
    {
        new() { Id = 1, Value = "ilkbahar", DisplayName = "İlkbahar" },
        new() { Id = 2, Value = "yaz", DisplayName = "Yaz" },
        new() { Id = 3, Value = "sonbahar", DisplayName = "Sonbahar" },
        new() { Id = 4, Value = "kis", DisplayName = "Kış" },
    });

    public Task<List<Thickness>> GetThicknessesAsync(CancellationToken cancellationToken) => Task.FromResult(new List<Thickness>
    {
        new() { Id = Ince, Value = "ince", DisplayName = "İnce" },
        new() { Id = Kalin, Value = "kalin", DisplayName = "Kalın" },
    });

    public Task<List<ClothingStatus>> GetClothingStatusesAsync(CancellationToken cancellationToken) => Task.FromResult(new List<ClothingStatus>
    {
        new() { Id = DraftStatusId, Value = ClothingStatusValues.Draft, DisplayName = "Taslak" },
        new() { Id = ApprovedStatusId, Value = ClothingStatusValues.Approved, DisplayName = "Onaylı" },
        new() { Id = DeletedStatusId, Value = ClothingStatusValues.Deleted, DisplayName = "Silindi" },
    });

    public Task<List<LabelField>> GetLabelFieldsAsync(CancellationToken cancellationToken) => Task.FromResult(new List<LabelField>
    {
        new() { Id = 1, Value = LabelFieldValues.Subtype, DisplayName = "Alt tür" },
        new() { Id = 2, Value = LabelFieldValues.MainColor, DisplayName = "Ana renk" },
        new() { Id = 3, Value = LabelFieldValues.Tone, DisplayName = "Ton" },
        new() { Id = 4, Value = LabelFieldValues.Pattern, DisplayName = "Desen" },
        new() { Id = 5, Value = LabelFieldValues.Style, DisplayName = "Tarz" },
        new() { Id = 6, Value = LabelFieldValues.Thickness, DisplayName = "Kalınlık" },
        new() { Id = 7, Value = LabelFieldValues.Season, DisplayName = "Mevsim" },
    });

    public Task<List<LabelChangeStage>> GetLabelChangeStagesAsync(CancellationToken cancellationToken) => Task.FromResult(new List<LabelChangeStage>
    {
        new() { Id = ApprovalStageId, Value = LabelChangeStageValues.Approval, DisplayName = "Onay" },
        new() { Id = LaterStageId, Value = LabelChangeStageValues.Later, DisplayName = "Sonradan" },
    });

    /// Dolap durumu hesabı (C4) için tek şablon: üst + alt, birer parça.
    public Task<List<TemplateRequirement>> GetTemplateRequirementsAsync(CancellationToken cancellationToken)
    {
        var topAndBottom = new OutfitTemplate { Id = 1, Value = OutfitTemplateValues.TopAndBottom, DisplayName = "Üst + alt" };
        return Task.FromResult(new List<TemplateRequirement>
        {
            new() { Id = 1, TemplateId = 1, Template = topAndBottom, CategoryId = Top.Id, Category = Top, MinRequired = 1 },
            new() { Id = 2, TemplateId = 1, Template = topAndBottom, CategoryId = Bottom.Id, Category = Bottom, MinRequired = 1 },
        });
    }

    public Task<List<TimesOfDay>> GetTimesOfDayAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task<List<WeatherCondition>> GetWeatherConditionsAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task<List<Method>> GetMethodsAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task<List<LearnedPickMode>> GetLearnedPickModesAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");

    public Task<List<ResultStatus>> GetResultStatusesAsync(CancellationToken cancellationToken) =>
        throw new NotImplementedException("Bu testte kullanılmıyor.");
}
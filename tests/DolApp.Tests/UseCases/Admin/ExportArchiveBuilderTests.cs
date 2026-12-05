using System.IO.Compression;
using System.Text;
using DolApp.Application.Options;
using DolApp.Application.UseCases.Admin.Export;
using DolApp.Core.Entities;

namespace DolApp.Tests.UseCases.Admin;

/// Dışa aktarma zip'inin içeriği (C10): 11 dosya, Z11'deki sütunlar, kimlik yerine katılımcı kodu, kişisel veri yok.
/// Kullanıcılar: Ayşe (ekip, K1), silinmiş hesap (K2). Ayşe'nin dolabı 7, silinmiş hesabın dolabı 8.

public class ExportArchiveBuilderTests
{
    private static readonly Guid AyseId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid DeletedUserId = Guid.Parse("99999999-8888-7777-6666-555555555555");
    private static readonly DateTime CreatedAt = new(2026, 12, 7, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Build_WritesElevenFilesWithExpectedNames()
    {
        var files = ReadZip(ExportArchiveBuilder.Build(CreateSnapshot()));

        Assert.Equal(
            new[]
            {
                "categories.csv", "clothes.csv", "comparison_sessions.csv", "comparisons.csv", "label_changes.csv",
                "learned_pick_modes.csv", "methods.csv", "model_predictions.csv", "outfit_changes.csv",
                "participants.csv", "result_statuses.csv",
            },
            files.Keys.OrderBy(name => name, StringComparer.Ordinal));
    }

    [Fact]
    public void Build_Participants_HasCodesAgeTypeAndFlags()
    {
        var files = ReadZip(ExportArchiveBuilder.Build(CreateSnapshot()));

        Assert.Equal(
            "participant_code,age_at_start,type,is_deleted,is_team,is_persona\n" +
            "K1,24,ekip,false,true,false\n" +
            "K2,,gercek,true,false,false\n",
            files["participants.csv"]);
    }

    [Fact]
    public void Build_SessionsAndClothes_UseParticipantCodeInsteadOfUserId()
    {
        var files = ReadZip(ExportArchiveBuilder.Build(CreateSnapshot()));

        Assert.Equal(
            "id,participant_code,city_id,district_id,target_date,time_of_day_id,event_style_id,wants_accessories,feels_like_temp,weather_condition_id,created_at\n" +
            "5,K1,6,80,2026-12-08,3,1,true,9.4,2,2026-12-07T09:30:00.000000Z\n",
            files["comparison_sessions.csv"]);

        var clothesLines = files["clothes.csv"].Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(
            "id,participant_code,subtype_id,category_id,style_ids,season_ids,thickness_id,min_temp,max_temp,main_color_id,tone_id,is_patterned,raw_color,status_id,created_at,approved_at,deleted_at,updated_at",
            clothesLines[0]);
        Assert.StartsWith("18,K1,3,1,\"{1,2}\",\"{1,3}\",1,10,30,11,1,false,#ffffff,2,", clothesLines[1]);
        Assert.StartsWith("19,K2,", clothesLines[2]);
    }

    [Fact]
    public void Build_ComparisonsAndChanges_KeepIdsArraysAndEmptyCells()
    {
        var files = ReadZip(ExportArchiveBuilder.Build(CreateSnapshot()));

        Assert.Equal(
            "id,session_id,sequence_no,left_method_id,rule_outfit,learned_outfit,accessories,result_id,learned_pick_mode_id,final_outfit,created_at,selected_at,completed_at\n" +
            "40,5,1,1,\"{18,26}\",\"{19,27}\",,4,1,,2026-12-07T09:30:00.000000Z,,\n",
            files["comparisons.csv"]);
        Assert.Equal(
            "id,comparison_id,order_no,category_id,method_id,old_item_id,new_item_id,created_at\n" +
            "3,40,1,1,1,18,,2026-12-07T09:30:00.000000Z\n",
            files["outfit_changes.csv"]);
    }

    [Fact]
    public void Build_LookupTables_HaveColumnsTheAnalysisReads()
    {
        var files = ReadZip(ExportArchiveBuilder.Build(CreateSnapshot()));

        Assert.Equal("id,value\n1,kural\n2,ogrenen\n", files["methods.csv"]);
        Assert.Equal("id,value\n1,ust\n", files["categories.csv"]);
        Assert.Equal("id,value,is_random\n1,model,false\n2,kesif,true\n", files["learned_pick_modes.csv"]);
        Assert.Equal(
            "id,value,result_key,selected,acceptance,in_preference_analysis,in_acceptance_analysis\n" +
            "4,KURAL_TEMIZ,KT,kural,temiz,true,true\n",
            files["result_statuses.csv"]);
    }

    [Fact]
    public void Build_ContainsNoUserIdsOrPersonalData()
    {
        var allText = string.Concat(ReadZip(ExportArchiveBuilder.Build(CreateSnapshot())).Values);

        Assert.DoesNotContain(AyseId.ToString(), allText);
        Assert.DoesNotContain(DeletedUserId.ToString(), allText);
        Assert.DoesNotContain("ayse@ornek.com", allText);
        Assert.DoesNotContain("Ayşe", allText);
        Assert.DoesNotContain("2002", allText);          // doğum yılı
        Assert.DoesNotContain(".webp", allText);         // görsel yolu
    }

    [Fact]
    public void Build_WritesUtf8WithoutBom()
    {
        var zipBytes = ExportArchiveBuilder.Build(CreateSnapshot());

        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        foreach (var entry in archive.Entries)
        {
            using var entryStream = entry.Open();
            var firstBytes = new byte[3];
            var read = entryStream.Read(firstBytes, 0, 3);
            Assert.False(read == 3 && firstBytes[0] == 0xEF && firstBytes[1] == 0xBB && firstBytes[2] == 0xBF,
                $"{entry.Name} BOM ile başlıyor.");
        }
    }

    [Fact]
    public void Build_WhenWardrobeOwnerIsUnknown_Throws()
    {
        var snapshot = CreateSnapshot() with
        {
            Clothes = new List<Clothe> { new() { Id = 50, WardrobeId = 999, StatusId = 2, CreatedAt = CreatedAt, UpdatedAt = CreatedAt } },
        };

        Assert.Throws<InvalidOperationException>(() => ExportArchiveBuilder.Build(snapshot));
    }

    private static ExportSnapshot CreateSnapshot()
    {
        var users = new[]
        {
            new User
            {
                Id = AyseId, FirstName = "Ayşe", LastName = "Yılmaz", Email = "ayse@ornek.com",
                BirthDate = new DateOnly(2002, 5, 14), CreatedAt = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc),
            },
            new User
            {
                Id = DeletedUserId, IsDeleted = true, CreatedAt = new DateTime(2026, 11, 21, 9, 0, 0, DateTimeKind.Utc),
            },
        };
        var study = new StudyOptions { TeamEmails = new[] { "ayse@ornek.com" }, StartDate = new DateOnly(2026, 12, 7) };

        return new ExportSnapshot(
            Participants: ParticipantCoder.Assign(users, study).Participants,
            WardrobeOwners: new Dictionary<long, Guid> { [7] = AyseId, [8] = DeletedUserId },
            Sessions: new List<ComparisonSession>
            {
                new()
                {
                    Id = 5, UserId = AyseId, CityId = 6, DistrictId = 80, TargetDate = new DateOnly(2026, 12, 8),
                    TimeOfDayId = 3, EventStyleId = 1, WantsAccessories = true, FeelsLikeTemp = 9.4m,
                    WeatherConditionId = 2, CreatedAt = CreatedAt,
                },
            },
            Comparisons: new List<Comparison>
            {
                new()
                {
                    Id = 40, SessionId = 5, SequenceNo = 1, LeftMethodId = 1, RuleOutfit = new() { 18, 26 },
                    LearnedOutfit = new() { 19, 27 }, Accessories = null, ResultId = 4, LearnedPickModeId = 1,
                    FinalOutfit = null, CreatedAt = CreatedAt,
                },
            },
            OutfitChanges: new List<OutfitChange>
            {
                new() { Id = 3, ComparisonId = 40, OrderNo = 1, CategoryId = 1, MethodId = 1, OldItemId = 18, NewItemId = null, CreatedAt = CreatedAt },
            },
            Clothes: new List<Clothe>
            {
                new()
                {
                    Id = 18, WardrobeId = 7, ImagePath = null, SubtypeId = 3, CategoryId = 1, StyleIds = new() { 1, 2 },
                    SeasonIds = new() { 1, 3 }, ThicknessId = 1, MinTemp = 10, MaxTemp = 30, MainColorId = 11, ToneId = 1,
                    IsPatterned = false, RawColor = "#ffffff", StatusId = 2, CreatedAt = CreatedAt, UpdatedAt = CreatedAt,
                },
                new() { Id = 19, WardrobeId = 8, StatusId = 3, CreatedAt = CreatedAt, UpdatedAt = CreatedAt },
            },
            ModelPredictions: new List<ModelPrediction>
            {
                new() { ClothingId = 18, SubtypeId = 3, SubtypeConfidence = 0.87m, MainColorId = 11, ToneId = 1, RawColor = "#fefefe", CreatedAt = CreatedAt },
            },
            LabelChanges: new List<LabelChange>
            {
                new() { Id = 1, ClothingId = 18, FieldId = 1, OldValue = "4", NewValue = "3", StageId = 1, CreatedAt = CreatedAt },
            },
            Methods: new List<Method>
            {
                new() { Id = 1, Value = "kural", DisplayName = "Kural" },
                new() { Id = 2, Value = "ogrenen", DisplayName = "Öğrenen" },
            },
            Categories: new List<Category> { new() { Id = 1, Value = "ust", DisplayName = "Üst" } },
            LearnedPickModes: new List<LearnedPickMode>
            {
                new() { Id = 1, Value = "model", DisplayName = "Model", IsRandom = false },
                new() { Id = 2, Value = "kesif", DisplayName = "Keşif", IsRandom = true },
            },
            ResultStatuses: new List<ResultStatus>
            {
                new()
                {
                    Id = 4, Value = "KURAL_TEMIZ", ResultKey = "KT", Selected = "kural", Acceptance = "temiz",
                    InPreferenceAnalysis = true, InAcceptanceAnalysis = true,
                },
            });
    }

    private static Dictionary<string, string> ReadZip(byte[] zipBytes)
    {
        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        return archive.Entries.ToDictionary(
            entry => entry.FullName,
            entry =>
            {
                using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
                return reader.ReadToEnd();
            });
    }
}
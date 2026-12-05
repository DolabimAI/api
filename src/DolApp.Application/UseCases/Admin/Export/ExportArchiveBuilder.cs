using System.IO.Compression;
using System.Text;
using DolApp.Core.Entities;

namespace DolApp.Application.UseCases.Admin.Export;

/// Dışa aktarma zip'inin içeriği (C10; API belgesi bölüm 5, 4. Hafta Planı Z11). Veritabanına gitmez; birim testiyle denenir.
/// 11 dosya yazar: 7 veri dosyası ve Ömer'in okuyucusunun (ml, analysis/export_format.json) kullandığı 4 liste tablosu.
/// Kullanıcı kimliği (UUID) hiçbir dosyaya yazılmaz; her yerde katılımcı kodu (K1, K2…) kullanılır.
/// Ad, soyad, e-posta, doğum tarihi ve görsel yolu hiçbir dosyada yoktur.

public static class ExportArchiveBuilder
{
    public const string ParticipantsFile = "participants.csv";
    public const string SessionsFile = "comparison_sessions.csv";
    public const string ComparisonsFile = "comparisons.csv";
    public const string OutfitChangesFile = "outfit_changes.csv";
    public const string ClothesFile = "clothes.csv";
    public const string ModelPredictionsFile = "model_predictions.csv";
    public const string LabelChangesFile = "label_changes.csv";
    public const string MethodsFile = "methods.csv";
    public const string CategoriesFile = "categories.csv";
    public const string LearnedPickModesFile = "learned_pick_modes.csv";
    public const string ResultStatusesFile = "result_statuses.csv";

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    public static byte[] Build(ExportSnapshot snapshot)
    {
        var codeByUserId = snapshot.Participants.ToDictionary(participant => participant.UserId, participant => participant.Code);

        var files = new List<(string Name, string Content)>
        {
            (ParticipantsFile, WriteParticipants(snapshot.Participants)),
            (SessionsFile, WriteSessions(snapshot.Sessions, codeByUserId)),
            (ComparisonsFile, WriteComparisons(snapshot.Comparisons)),
            (OutfitChangesFile, WriteOutfitChanges(snapshot.OutfitChanges)),
            (ClothesFile, WriteClothes(snapshot.Clothes, snapshot.WardrobeOwners, codeByUserId)),
            (ModelPredictionsFile, WriteModelPredictions(snapshot.ModelPredictions)),
            (LabelChangesFile, WriteLabelChanges(snapshot.LabelChanges)),
            (MethodsFile, WriteMethods(snapshot.Methods)),
            (CategoriesFile, WriteCategories(snapshot.Categories)),
            (LearnedPickModesFile, WriteLearnedPickModes(snapshot.LearnedPickModes)),
            (ResultStatusesFile, WriteResultStatuses(snapshot.ResultStatuses)),
        };

        using var memoryStream = new MemoryStream();
        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in files)
            {
                var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
                using var entryStream = entry.Open();
                var bytes = Utf8WithoutBom.GetBytes(content);
                entryStream.Write(bytes, 0, bytes.Length);
            }
        }
        return memoryStream.ToArray();
    }

    private static string WriteParticipants(IEnumerable<Participant> participants)
    {
        var csv = new CsvWriter("participant_code", "age_at_start", "type", "is_deleted", "is_team", "is_persona");
        foreach (var participant in participants)
            csv.WriteRow(participant.Code, participant.AgeAtStart, participant.Type,
                participant.IsDeleted, participant.IsTeam, participant.IsPersona);
        return csv.ToString();
    }

    private static string WriteSessions(IEnumerable<ComparisonSession> sessions, Dictionary<Guid, string> codeByUserId)
    {
        var csv = new CsvWriter("id", "participant_code", "city_id", "district_id", "target_date", "time_of_day_id",
            "event_style_id", "wants_accessories", "feels_like_temp", "weather_condition_id", "created_at");
        foreach (var session in sessions)
            csv.WriteRow(session.Id, CodeOf(session.UserId, codeByUserId), session.CityId, session.DistrictId,
                session.TargetDate, session.TimeOfDayId, session.EventStyleId, session.WantsAccessories,
                session.FeelsLikeTemp, session.WeatherConditionId, session.CreatedAt);
        return csv.ToString();
    }

    private static string WriteComparisons(IEnumerable<Comparison> comparisons)
    {
        var csv = new CsvWriter("id", "session_id", "sequence_no", "left_method_id", "rule_outfit", "learned_outfit",
            "accessories", "result_id", "learned_pick_mode_id", "final_outfit", "created_at", "selected_at", "completed_at");
        foreach (var comparison in comparisons)
            csv.WriteRow(comparison.Id, comparison.SessionId, comparison.SequenceNo, comparison.LeftMethodId,
                comparison.RuleOutfit, comparison.LearnedOutfit, comparison.Accessories, comparison.ResultId,
                comparison.LearnedPickModeId, comparison.FinalOutfit, comparison.CreatedAt, comparison.SelectedAt,
                comparison.CompletedAt);
        return csv.ToString();
    }

    private static string WriteOutfitChanges(IEnumerable<OutfitChange> outfitChanges)
    {
        var csv = new CsvWriter("id", "comparison_id", "order_no", "category_id", "method_id", "old_item_id",
            "new_item_id", "created_at");
        foreach (var change in outfitChanges)
            csv.WriteRow(change.Id, change.ComparisonId, change.OrderNo, change.CategoryId, change.MethodId,
                change.OldItemId, change.NewItemId, change.CreatedAt);
        return csv.ToString();
    }

    private static string WriteClothes(IEnumerable<Clothe> clothes, Dictionary<long, Guid> wardrobeOwners,
        Dictionary<Guid, string> codeByUserId)
    {
        var csv = new CsvWriter("id", "participant_code", "subtype_id", "category_id", "style_ids", "season_ids",
            "thickness_id", "min_temp", "max_temp", "main_color_id", "tone_id", "is_patterned", "raw_color",
            "status_id", "created_at", "approved_at", "deleted_at", "updated_at");
        foreach (var clothe in clothes)
        {
            var ownerId = wardrobeOwners.TryGetValue(clothe.WardrobeId, out var userId)
                ? userId
                : throw new InvalidOperationException($"Dolabın sahibi bulunamadı (dolap {clothe.WardrobeId}).");
            csv.WriteRow(clothe.Id, CodeOf(ownerId, codeByUserId), clothe.SubtypeId, clothe.CategoryId,
                clothe.StyleIds, clothe.SeasonIds, clothe.ThicknessId, clothe.MinTemp, clothe.MaxTemp,
                clothe.MainColorId, clothe.ToneId, clothe.IsPatterned, clothe.RawColor, clothe.StatusId,
                clothe.CreatedAt, clothe.ApprovedAt, clothe.DeletedAt, clothe.UpdatedAt);
        }
        return csv.ToString();
    }

    private static string WriteModelPredictions(IEnumerable<ModelPrediction> modelPredictions)
    {
        var csv = new CsvWriter("clothing_id", "subtype_id", "subtype_confidence", "main_color_id", "tone_id",
            "is_patterned", "raw_color", "created_at");
        foreach (var prediction in modelPredictions)
            csv.WriteRow(prediction.ClothingId, prediction.SubtypeId, prediction.SubtypeConfidence,
                prediction.MainColorId, prediction.ToneId, prediction.IsPatterned, prediction.RawColor,
                prediction.CreatedAt);
        return csv.ToString();
    }

    private static string WriteLabelChanges(IEnumerable<LabelChange> labelChanges)
    {
        var csv = new CsvWriter("id", "clothing_id", "field_id", "old_value", "new_value", "stage_id", "created_at");
        foreach (var change in labelChanges)
            csv.WriteRow(change.Id, change.ClothingId, change.FieldId, change.OldValue, change.NewValue,
                change.StageId, change.CreatedAt);
        return csv.ToString();
    }

    private static string WriteMethods(IEnumerable<Method> methods)
    {
        var csv = new CsvWriter("id", "value");
        foreach (var method in methods)
            csv.WriteRow(method.Id, method.Value);
        return csv.ToString();
    }

    private static string WriteCategories(IEnumerable<Category> categories)
    {
        var csv = new CsvWriter("id", "value");
        foreach (var category in categories)
            csv.WriteRow(category.Id, category.Value);
        return csv.ToString();
    }

    private static string WriteLearnedPickModes(IEnumerable<LearnedPickMode> learnedPickModes)
    {
        var csv = new CsvWriter("id", "value", "is_random");
        foreach (var mode in learnedPickModes)
            csv.WriteRow(mode.Id, mode.Value, mode.IsRandom);
        return csv.ToString();
    }

    private static string WriteResultStatuses(IEnumerable<ResultStatus> resultStatuses)
    {
        var csv = new CsvWriter("id", "value", "result_key", "selected", "acceptance", "in_preference_analysis",
            "in_acceptance_analysis");
        foreach (var status in resultStatuses)
            csv.WriteRow(status.Id, status.Value, status.ResultKey, status.Selected, status.Acceptance,
                status.InPreferenceAnalysis, status.InAcceptanceAnalysis);
        return csv.ToString();
    }

    /// Oturum ve parça her zaman bir kullanıcıya bağlıdır (yabancı anahtar); bulunamazsa veri tutarsızdır, 500 döner.
    private static string CodeOf(Guid userId, Dictionary<Guid, string> codeByUserId) =>
        codeByUserId.TryGetValue(userId, out var code)
            ? code
            : throw new InvalidOperationException("Katılımcı kodu bulunamadı.");
}

/// Zip'e girecek her şey: handler veritabanından okur, ExportArchiveBuilder yazar.

public record ExportSnapshot(
    List<Participant> Participants,
    Dictionary<long, Guid> WardrobeOwners,
    List<ComparisonSession> Sessions,
    List<Comparison> Comparisons,
    List<OutfitChange> OutfitChanges,
    List<Clothe> Clothes,
    List<ModelPrediction> ModelPredictions,
    List<LabelChange> LabelChanges,
    List<Method> Methods,
    List<Category> Categories,
    List<LearnedPickMode> LearnedPickModes,
    List<ResultStatus> ResultStatuses);
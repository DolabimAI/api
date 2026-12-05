using System.Globalization;
using DolApp.Application.Interfaces;
using DolApp.Application.Options;
using DolApp.Core.Constants;
using DolApp.Core.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DolApp.Application.UseCases.Admin.Export;

/// Ekip ucu: araştırma verisinin dışa aktarılması (C10; API belgesi bölüm 5, 4. Hafta Planı Z11). Akış:
///   1) Anahtar kontrolü (AdminKeyCheck). Ayar boşsa, başlık yoksa ya da yanlışsa 403 forbidden; veritabanına gidilmez.
///   2) Kullanıcılar okunur ve katılımcı kodları verilir (ParticipantCoder). Bir e-posta hem ekip hem persona
///      listesindeyse yalnızca sayısı loga yazılır (e-posta yazılmaz).
///   3) Oturumlar, kartlar, değişiklikler, taslak olmayan parçalar, model tahminleri, etiket düzeltmeleri ve liste
///      tabloları okunur. Hepsi yalnızca okumadır; hiçbir şey yazılmaz.
///   4) Zip bellekte kurulur (ExportArchiveBuilder); dosya adı dışa aktarma anının UTC zamanıyla verilir.
/// Silinmiş hesaplar da dışa aktarılır (is_deleted = true, yaş boş); analize alınıp alınmayacağı analiz tarafının
/// kararıdır (ekip kararı, 5 Ara: dahil).

public class ExportHandler : IRequestHandler<ExportRequest, ExportResponse>
{
    private readonly IExportRepository _exportRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly AdminOptions _adminOptions;
    private readonly StudyOptions _studyOptions;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ExportHandler> _logger;

    public ExportHandler(
        IExportRepository exportRepository,
        ILookupRepository lookupRepository,
        AdminOptions adminOptions,
        StudyOptions studyOptions,
        IDateTimeProvider dateTimeProvider,
        ILogger<ExportHandler> logger)
    {
        _exportRepository = exportRepository;
        _lookupRepository = lookupRepository;
        _adminOptions = adminOptions;
        _studyOptions = studyOptions;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<ExportResponse> Handle(ExportRequest request, CancellationToken cancellationToken)
    {
        // 1) Anahtar
        if (!AdminKeyCheck.IsValid(request.AdminKey, _adminOptions.Key))
        {
            if (string.IsNullOrWhiteSpace(_adminOptions.Key))
                _logger.LogWarning("Dışa aktarma reddedildi: Admin:Key ayarı boş, uç kapalı.");
            else
                _logger.LogWarning("Dışa aktarma reddedildi: X-Admin-Key başlığı yok ya da yanlış.");
            throw new AppException(403, ErrorCodes.Forbidden, ErrorMessages.Forbidden);
        }

        // 2) Katılımcılar
        var users = await _exportRepository.GetUsersAsync(cancellationToken);
        var assignment = ParticipantCoder.Assign(users, _studyOptions);
        if (assignment.EmailsInBothLists > 0)
        {
            _logger.LogWarning(
                "Study ayarında {Count} e-posta hem TeamEmails hem PersonaEmails listesinde; bu hesaplar persona sayıldı.",
                assignment.EmailsInBothLists);
        }

        // 3) Veriler ve liste tabloları
        var clothingStatuses = await _lookupRepository.GetClothingStatusesAsync(cancellationToken);
        var draftStatusId = clothingStatuses.First(status => status.Value == ClothingStatusValues.Draft).Id;

        var snapshot = new ExportSnapshot(
            assignment.Participants,
            await _exportRepository.GetWardrobeOwnersAsync(cancellationToken),
            await _exportRepository.GetSessionsAsync(cancellationToken),
            await _exportRepository.GetComparisonsAsync(cancellationToken),
            await _exportRepository.GetOutfitChangesAsync(cancellationToken),
            await _exportRepository.GetClothesAsync(draftStatusId, cancellationToken),
            await _exportRepository.GetModelPredictionsAsync(draftStatusId, cancellationToken),
            await _exportRepository.GetLabelChangesAsync(draftStatusId, cancellationToken),
            await _lookupRepository.GetMethodsAsync(cancellationToken),
            await _lookupRepository.GetCategoriesAsync(cancellationToken),
            await _lookupRepository.GetLearnedPickModesAsync(cancellationToken),
            await _lookupRepository.GetResultStatusesAsync(cancellationToken));

        // 4) Zip
        var content = ExportArchiveBuilder.Build(snapshot);
        var exportedAtUtc = _dateTimeProvider.UtcNow;
        var fileName = "dolapp_export_" + exportedAtUtc.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture) + ".zip";

        _logger.LogInformation(
            "Dışa aktarma hazırlandı: {Participants} katılımcı, {Sessions} oturum, {Comparisons} kart, {Changes} değişiklik, {Clothes} parça.",
            snapshot.Participants.Count, snapshot.Sessions.Count, snapshot.Comparisons.Count,
            snapshot.OutfitChanges.Count, snapshot.Clothes.Count);

        return new ExportResponse(content, fileName);
    }
}
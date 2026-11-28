using DolApp.Application.Interfaces;
using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Constants;
using DolApp.Core.Errors;
using MediatR;

namespace DolApp.Application.UseCases.Comparisons.CompleteComparison;

/// Son karar (FR-22, FR-23; S8). Araştırmanın asıl verisi burada yazılır. Akış:
///   1) Kart kullanıcınınsa getirilir; değilse ya da yoksa 404 not_found.
///   2) Kombinin kaynağı karttan bulunur:
///      - tek kart ve BEKLIYOR → AYNI (tek kart seçilmeden doğrudan son karara gelir),
///      - iki kart ve KURAL_SECILDI / OGRENEN_SECILDI → kural / öğrenen,
///      - iki kart ve hâlâ BEKLIYOR → 409 not_selected,
///      - diğer her durum (son karar verilmiş, HICBIRI, TEPKISIZ) → 409 already_answered.
///   3) Parça değişiklikleri (outfit_changes) okunur; yöntemi ortak_kural olmayan satır varsa "ana parçada değişiklik var".
///   4) Sonuç ComparisonOutcome ile hesaplanır (9 sonuç); final_outfit = kombin + aksesuarlar, değişiklikler uygulanmış.
///   5) Koşullu güncelleme: "yalnızca sonuç hâlâ okuduğumuz gibiyse" sonuç, final_outfit ve completed_at yazılır.
///      Aynı anda gelen ikinci istek (çift tıklama) satır bulamaz ve 409 already_answered alır.
///   6) Cevap { completed: true }; sonuç değeri dönmez.

public class CompleteComparisonHandler : IRequestHandler<CompleteComparisonRequest, CompleteComparisonResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IComparisonRepository _comparisonRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CompleteComparisonHandler(
        ICurrentUser currentUser,
        IComparisonRepository comparisonRepository,
        ILookupRepository lookupRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _currentUser = currentUser;
        _comparisonRepository = comparisonRepository;
        _lookupRepository = lookupRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<CompleteComparisonResponse> Handle(CompleteComparisonRequest request, CancellationToken cancellationToken)
    {
        // 1) Sahiplik
        var comparison = await _comparisonRepository.GetForUserAsync(request.ComparisonId, _currentUser.UserId, cancellationToken)
            ?? throw new AppException(404, ErrorCodes.NotFound, ErrorMessages.NotFound);

        // 2) Kaynak
        var resultStatuses = await _lookupRepository.GetResultStatusesAsync(cancellationToken);
        long ResultIdOf(string value) => resultStatuses.First(resultStatus => resultStatus.Value == value).Id;
        var pendingResultId = ResultIdOf(ResultStatusValues.Pending);

        OutfitSource source;
        if (ComparisonRules.IsSingleCard(comparison))
        {
            if (comparison.ResultId != pendingResultId)
                throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);
            source = OutfitSource.Same;
        }
        else if (comparison.ResultId == pendingResultId)
            throw new AppException(409, ErrorCodes.NotSelected, ErrorMessages.NotSelected);
        else if (comparison.ResultId == ResultIdOf(ResultStatusValues.RuleSelected))
            source = OutfitSource.Rule;
        else if (comparison.ResultId == ResultIdOf(ResultStatusValues.LearnedSelected))
            source = OutfitSource.Learned;
        else
            throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);

        // 3) Parça değişiklikleri
        var methods = await _lookupRepository.GetMethodsAsync(cancellationToken);
        var sharedRuleMethodId = methods.First(method => method.Value == MethodValues.SharedRule).Id;
        var outfitChanges = await _comparisonRepository.GetOutfitChangesAsync(comparison.Id, cancellationToken);

        // 4) Sonuç ve son kombin
        var decision = request.Decision!;   // validator "liked" ya da "not_liked" olduğunu garanti eder
        var hasMainChange = ComparisonOutcome.HasMainChange(outfitChanges, sharedRuleMethodId);
        var finalResultId = ResultIdOf(ComparisonOutcome.ResultValue(source, decision, hasMainChange));
        var finalOutfit = ComparisonOutcome.BuildFinalOutfit(
            ComparisonOutcome.OutfitOf(comparison, source), comparison.Accessories, outfitChanges);

        // 5) Koşullu güncelleme (tek komut)
        var isCompleted = await _comparisonRepository.TryCompleteAsync(
            comparison.Id, comparison.ResultId, finalResultId, finalOutfit, _dateTimeProvider.UtcNow, cancellationToken);
        if (!isCompleted)
            throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);

        return new CompleteComparisonResponse { Completed = true };
    }
}
using DolApp.Application.Interfaces;
using DolApp.Application.Models;
using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Constants;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DolApp.Application.UseCases.Comparisons.RejectBoth;

/// "İkisi de olmaz" (FR-21; S7). Akış:
///   1) Kart kullanıcınınsa getirilir (oturumuyla); değilse ya da yoksa 404 not_found.
///   2) Tek kartta red yok: 400 invalid_request. 3) Kart cevap beklemiyorsa 409 already_answered (hızlı yol).
///   4) Bağlam oturumdan kurulur (hava yeniden çekilmez: aynı oturum, aynı koşullar).
///   5) Redler: oturumda daha önce HICBIRI olmuş kartların ve bu kartın iki kombini (ComparisonRules).
///   6) Python /recommend, redlerle. Python sorunu 502 recommendation_failed (istemciden); bu durumda hiçbir şey
///      yazılmaz, kart BEKLIYOR kalır ve kullanıcı tekrar deneyebilir. Python'u beklerken açık veritabanı işlemi yoktur.
///   7a) Aday yoksa: kart HICBIRI + completed_at; cevap { noMoreCandidates: true }.
///   7b) Aday varsa: gelen parçalar kontrol edilir (C5'teki gibi, değilse 502), yeni kart kurulur (sıra +1, BEKLIYOR,
///       kural kartı rastgele sola ya da sağa), görsel bağlantıları alınır; ardından tek işlemde kart HICBIRI +
///       completed_at ve yeni kart yazılır. Cevap yeni kart.
///   Yazma her iki yolda da son adımdır ve koşulludur: aynı anda gelen ikinci istek (çift tıklama, T-23) 409 alır.
/// 4–6. adımlardaki hazırlık CreateSessionHandler'la aynı hesabı yapar (bağlamın kaynağı farklı: form yerine oturum).

public class RejectBothHandler : IRequestHandler<RejectBothRequest, RejectBothResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IWardrobeRepository _wardrobeRepository;
    private readonly IClothingRepository _clothingRepository;
    private readonly IComparisonRepository _comparisonRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IOutfitRecommender _outfitRecommender;
    private readonly IImageStorage _imageStorage;
    private readonly IRandomProvider _randomProvider;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<RejectBothHandler> _logger;

    public RejectBothHandler(
        ICurrentUser currentUser,
        IWardrobeRepository wardrobeRepository,
        IClothingRepository clothingRepository,
        IComparisonRepository comparisonRepository,
        ILookupRepository lookupRepository,
        IOutfitRecommender outfitRecommender,
        IImageStorage imageStorage,
        IRandomProvider randomProvider,
        IDateTimeProvider dateTimeProvider,
        ILogger<RejectBothHandler> logger)
    {
        _currentUser = currentUser;
        _wardrobeRepository = wardrobeRepository;
        _clothingRepository = clothingRepository;
        _comparisonRepository = comparisonRepository;
        _lookupRepository = lookupRepository;
        _outfitRecommender = outfitRecommender;
        _imageStorage = imageStorage;
        _randomProvider = randomProvider;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<RejectBothResponse> Handle(RejectBothRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        // 1) Sahiplik
        var comparison = await _comparisonRepository.GetForUserAsync(request.ComparisonId, userId, cancellationToken)
            ?? throw new AppException(404, ErrorCodes.NotFound, ErrorMessages.NotFound);
        var session = comparison.Session;

        // 2) Tek kart
        if (ComparisonRules.IsSingleCard(comparison))
            throw new AppException(400, ErrorCodes.InvalidRequest, ErrorMessages.InvalidRequest);

        // 3) Hâlâ cevap bekliyor mu (hızlı yol)
        var resultStatuses = await _lookupRepository.GetResultStatusesAsync(cancellationToken);
        var pendingResultId = resultStatuses.First(resultStatus => resultStatus.Value == ResultStatusValues.Pending).Id;
        var neitherResultId = resultStatuses.First(resultStatus => resultStatus.Value == ResultStatusValues.Neither).Id;
        if (comparison.ResultId != pendingResultId)
            throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);

        // 4) Bağlam oturumdan
        var weatherConditions = await _lookupRepository.GetWeatherConditionsAsync(cancellationToken);
        var weatherCondition = weatherConditions.First(condition => condition.Id == session.WeatherConditionId);
        var timesOfDay = await _lookupRepository.GetTimesOfDayAsync(cancellationToken);
        var timeOfDay = timesOfDay.First(timeOfDayItem => timeOfDayItem.Id == session.TimeOfDayId);
        var styles = await _lookupRepository.GetStylesAsync(cancellationToken);
        var eventStyle = styles.First(style => style.Id == session.EventStyleId);

        var context = new RecommendationContext
        {
            FeelsLikeTemp = session.FeelsLikeTemp,
            WeatherCondition = weatherCondition.Value,
            TimeOfDay = timeOfDay.Value,
            IsDaytime = timeOfDay.IsDaytime,
            EventStyle = eventStyle.Value,
            WantsAccessories = session.WantsAccessories,
        };

        // Parçalar ve geçmiş (CreateSessionHandler'daki hesap)
        var wardrobeId = await _wardrobeRepository.GetWardrobeIdByUserIdAsync(userId, cancellationToken)
            ?? throw new AppException(404, ErrorCodes.NotFound, ErrorMessages.NotFound);
        var clothingStatuses = await _lookupRepository.GetClothingStatusesAsync(cancellationToken);
        var approvedStatusId = clothingStatuses.First(status => status.Value == ClothingStatusValues.Approved).Id;
        var approvedClothes = await _clothingRepository.GetApprovedAsync(wardrobeId, approvedStatusId, cancellationToken);

        var learningResultIds = resultStatuses
            .Where(resultStatus => ResultStatusValues.LearningResultKeys.Contains(resultStatus.ResultKey))
            .Select(resultStatus => resultStatus.Id)
            .ToList();
        var learningHistory = await _comparisonRepository.GetLearningHistoryAsync(userId, learningResultIds, cancellationToken);
        var historyItemIds = RecommendationRequestBuilder.CollectHistoryItemIds(learningHistory);
        var historyClothes = historyItemIds.Count == 0
            ? new List<Clothe>()
            : await _clothingRepository.GetByIdsAsync(wardrobeId, historyItemIds, cancellationToken);

        var lookups = RecommendationLookups.Create(
            await _lookupRepository.GetSubtypesAsync(cancellationToken),
            await _lookupRepository.GetCategoriesAsync(cancellationToken),
            await _lookupRepository.GetColorsAsync(cancellationToken),
            await _lookupRepository.GetTonesAsync(cancellationToken),
            styles,
            clothingStatuses,
            weatherConditions,
            resultStatuses);

        // 5) Redler
        var sessionComparisons = await _comparisonRepository.GetBySessionAsync(session.Id, cancellationToken);
        var rejectedOutfits = ComparisonRules.CollectRejectedOutfits(sessionComparisons, neitherResultId, comparison);

        var recommendationRequest = RecommendationRequestBuilder.Build(
            userId, context, approvedClothes, learningHistory, historyClothes, lookups, rejectedOutfits);

        if (recommendationRequest.Wardrobe.Count < approvedClothes.Count
            || recommendationRequest.History.Count < learningHistory.Count)
        {
            _logger.LogWarning(
                "İkisi de olmaz isteği eksik gönderildi (kullanıcı {UserId}): dolap {SentItems}/{ApprovedItems} parça, geçmiş {SentHistory}/{LearningHistory} karar.",
                userId, recommendationRequest.Wardrobe.Count, approvedClothes.Count,
                recommendationRequest.History.Count, learningHistory.Count);
        }

        // 6) Python
        var recommendation = await _outfitRecommender.RecommendAsync(recommendationRequest, cancellationToken);
        var completedAtUtc = _dateTimeProvider.UtcNow;

        // 7a) Aday kalmadı: yalnızca HICBIRI
        if (!recommendation.HasCandidates)
        {
            var isRejected = await _comparisonRepository.TryRejectBothAsync(
                comparison.Id, pendingResultId, neitherResultId, completedAtUtc, null, cancellationToken);
            if (!isRejected)
                throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);

            return new RejectBothResponse { NoMoreCandidates = true };
        }

        // 7b) Cevabın kontrolü: Python yalnızca gönderilen dolaptan seçebilir
        var approvedClothesById = approvedClothes.ToDictionary(clothe => clothe.Id);
        var returnedItemIds = recommendation.RuleItemIds
            .Concat(recommendation.LearnedItemIds)
            .Concat(recommendation.AccessoryIds);
        var learnedPickModes = await _lookupRepository.GetLearnedPickModesAsync(cancellationToken);
        var learnedPickMode = learnedPickModes.FirstOrDefault(mode => mode.Value == recommendation.LearnedPickMode);
        if (returnedItemIds.Any(itemId => !approvedClothesById.ContainsKey(itemId)) || learnedPickMode is null)
            throw new AppException(502, ErrorCodes.RecommendationFailed, ErrorMessages.RecommendationFailed);

        // Yeni kart: sıra +1, kural kartı rastgele sola ya da sağa (tek kartta kural solda)
        var methods = await _lookupRepository.GetMethodsAsync(cancellationToken);
        var ruleMethodId = methods.First(method => method.Value == MethodValues.Rule).Id;
        var learnedMethodId = methods.First(method => method.Value == MethodValues.Learned).Id;
        var leftMethodId = recommendation.IsSameOutfit || _randomProvider.NextBool() ? ruleMethodId : learnedMethodId;

        var nextComparison = new Comparison
        {
            SessionId = session.Id,
            SequenceNo = sessionComparisons.Max(sessionComparison => sessionComparison.SequenceNo) + 1,
            LeftMethodId = leftMethodId,
            RuleOutfit = recommendation.RuleItemIds,
            LearnedOutfit = recommendation.LearnedItemIds,
            Accessories = recommendation.AccessoryIds,
            ResultId = pendingResultId,
            LearnedPickModeId = learnedPickMode.Id,
        };

        // Görsel bağlantıları yazmadan önce (select'teki gibi): depolama hata verirse hiçbir şey yazılmamış olur.
        var imagePaths = ComparisonCardMapper.CollectImagePaths(nextComparison, approvedClothesById);
        IReadOnlyDictionary<string, string> imageUrls = imagePaths.Count == 0
            ? new Dictionary<string, string>()
            : await _imageStorage.CreateSignedUrlsAsync(imagePaths, cancellationToken);

        // Tek işlem, son adım: kart HICBIRI + completed_at ve yeni kart
        var isReplaced = await _comparisonRepository.TryRejectBothAsync(
            comparison.Id, pendingResultId, neitherResultId, completedAtUtc, nextComparison, cancellationToken);
        if (!isReplaced)
            throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);

        return new RejectBothResponse
        {
            NoMoreCandidates = false,
            Comparison = ComparisonCardMapper.ToCard(nextComparison, ruleMethodId, approvedClothesById, imageUrls),
        };
    }
}
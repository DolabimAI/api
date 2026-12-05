using DolApp.Application.Interfaces;
using DolApp.Application.Models;
using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Constants;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DolApp.Application.UseCases.Comparisons.SwapItem;

/// Parça ya da aksesuar değiştirme (FR-21; S8). "Değişiklikle kabul" sonucu ve değişiklik sayısı bu uca dayanır. Akış:
///   1) Kart kullanıcınınsa getirilir; değilse ya da yoksa 404 not_found (T-17).
///   2) Kart değiştirmeye açık mı, kombin kimden: tek kart BEKLIYOR ya da seçilmiş iki kart; iki kart hâlâ BEKLIYOR
///      → 409 not_selected; sonuçlanmış kart → 409 already_answered (ComparisonRules.ResolveOpenSource, C7 ile aynı kural).
///   3) Kombinin o anki hâli: kartın kombini ve aksesuarları, bu kartın outfit_changes satırları uygulanmış.
///   4) Hedef: categoryId bu kombindeki bir ana parçanın kategorisi, accessoryId bu kombindeki bir aksesuar olmalı;
///      değilse 400 invalid_id.
///   5a) Aksesuar kaldırma: Python'a gidilmez; yeni parçası boş, yöntemi ortak_kural olan satır yazılır → { newItem: null }.
///   5b) Değiştirme: Python /swap, oturumun bağlamıyla (hava yeniden çekilmez). Ana parçada kartın yöntemi (tek kartta
///       kural), aksesuarda ortak_kural. Dışlananlar: değişecek parça ve bu kartta daha önce değiştirilmiş parçalar.
///       Geçmiş yalnızca öğrenen yöntemde gider. Uygun parça yoksa hiçbir şey yazılmaz → { newItem: null, noAlternative: true }.
///   6) Python'un önerdiği parça kontrol edilir: dolapta onaylı, aynı kategoride, dışlanmamış ve kombinde olmayan
///      bir parça olmalı; değilse 502 recommendation_failed.
///   7) Görsel bağlantısı yazmadan önce alınır (select'teki gerekçe: depo hata verirse hiçbir şey yazılmamış olur).
///   8) Koşullu ekleme: kart hâlâ okunduğu durumdaysa satır yazılır (tek işlem). Bu arada kart sonuçlandıysa ya da
///      aynı sıra no başka bir istekte yazıldıysa 409 already_answered. Python'u beklerken veritabanı işlemi açık değildir.

public class SwapItemHandler : IRequestHandler<SwapItemRequest, SwapItemResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IComparisonRepository _comparisonRepository;
    private readonly IWardrobeRepository _wardrobeRepository;
    private readonly IClothingRepository _clothingRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IOutfitRecommender _outfitRecommender;
    private readonly IImageStorage _imageStorage;
    private readonly ILogger<SwapItemHandler> _logger;

    public SwapItemHandler(
        ICurrentUser currentUser,
        IComparisonRepository comparisonRepository,
        IWardrobeRepository wardrobeRepository,
        IClothingRepository clothingRepository,
        ILookupRepository lookupRepository,
        IOutfitRecommender outfitRecommender,
        IImageStorage imageStorage,
        ILogger<SwapItemHandler> logger)
    {
        _currentUser = currentUser;
        _comparisonRepository = comparisonRepository;
        _wardrobeRepository = wardrobeRepository;
        _clothingRepository = clothingRepository;
        _lookupRepository = lookupRepository;
        _outfitRecommender = outfitRecommender;
        _imageStorage = imageStorage;
        _logger = logger;
    }

    public async Task<SwapItemResponse> Handle(SwapItemRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        // 1) Sahiplik
        var comparison = await _comparisonRepository.GetForUserAsync(request.ComparisonId, userId, cancellationToken)
            ?? throw new AppException(404, ErrorCodes.NotFound, ErrorMessages.NotFound);
        var session = comparison.Session;

        // 2) Kart açık mı, kombin kimden
        var resultStatuses = await _lookupRepository.GetResultStatusesAsync(cancellationToken);
        long ResultIdOf(string value) => resultStatuses.First(resultStatus => resultStatus.Value == value).Id;
        var source = ComparisonRules.ResolveOpenSource(
            comparison,
            ResultIdOf(ResultStatusValues.Pending),
            ResultIdOf(ResultStatusValues.RuleSelected),
            ResultIdOf(ResultStatusValues.LearnedSelected));

        // 3) Kombinin o anki hâli. Kombindeki ve değişikliklerdeki parçalar silinmiş olsa da okunur (kategori için).
        var outfitChanges = await _comparisonRepository.GetOutfitChangesAsync(comparison.Id, cancellationToken);
        var wardrobeId = await _wardrobeRepository.GetWardrobeIdByUserIdAsync(userId, cancellationToken)
            ?? throw new AppException(404, ErrorCodes.NotFound, ErrorMessages.NotFound);
        var cardOutfit = ComparisonOutcome.OutfitOf(comparison, source);
        var cardAccessories = comparison.Accessories ?? new List<long>();
        var involvedItemIds = cardOutfit
            .Concat(cardAccessories)
            .Concat(outfitChanges.Select(outfitChange => outfitChange.OldItemId))
            .Concat(outfitChanges.Where(outfitChange => outfitChange.NewItemId is not null)
                .Select(outfitChange => outfitChange.NewItemId!.Value))
            .Distinct()
            .ToList();
        var involvedClothes = await _clothingRepository.GetByIdsAsync(wardrobeId, involvedItemIds, cancellationToken);

        var categories = await _lookupRepository.GetCategoriesAsync(cancellationToken);
        var categoryValueById = categories.ToDictionary(category => category.Id, category => category.Value);
        var categoryByItemId = involvedClothes
            .Where(clothe => clothe.CategoryId is not null && categoryValueById.ContainsKey(clothe.CategoryId.Value))
            .ToDictionary(clothe => clothe.Id, clothe => categoryValueById[clothe.CategoryId!.Value]);

        var currentOutfit = SwapPlanner.BuildCurrentOutfit(cardOutfit, cardAccessories, outfitChanges, categoryByItemId);

        // 4) Hedef
        var isAccessory = request.AccessoryId is not null;   // validator ikisinden yalnızca birinin geldiğini garanti eder
        long targetItemId;
        string targetCategory;
        if (isAccessory)
        {
            targetItemId = request.AccessoryId!.Value;
            if (!currentOutfit.AccessoryIds.Contains(targetItemId))
                throw new AppException(400, ErrorCodes.InvalidId, ErrorMessages.InvalidId);
            targetCategory = CategoryValues.Accessory;
        }
        else
        {
            if (!categoryValueById.TryGetValue(request.CategoryId!.Value, out var requestedCategory))
                throw new AppException(400, ErrorCodes.InvalidId, ErrorMessages.InvalidId);
            targetItemId = SwapPlanner.FindItemOfCategory(currentOutfit.ItemIds, categoryByItemId, requestedCategory)
                ?? throw new AppException(400, ErrorCodes.InvalidId, ErrorMessages.InvalidId);
            targetCategory = requestedCategory;
        }

        var targetCategoryId = categories.First(category => category.Value == targetCategory).Id;
        var methods = await _lookupRepository.GetMethodsAsync(cancellationToken);
        var methodValue = SwapPlanner.MethodValue(source, isAccessory);
        var outfitChangeToAdd = new OutfitChange
        {
            ComparisonId = comparison.Id,
            OrderNo = SwapPlanner.NextOrderNo(outfitChanges),
            CategoryId = targetCategoryId,
            MethodId = methods.First(method => method.Value == methodValue).Id,
            OldItemId = targetItemId,
        };

        // 5a) Aksesuar kaldırma: Python'a gidilmez
        if (isAccessory && request.Action == SwapItemRequest.RemoveAction)
        {
            await AddOutfitChangeOrThrowAsync(outfitChangeToAdd, comparison.ResultId, cancellationToken);
            return new SwapItemResponse { NewItem = null };
        }

        // 5b) Python /swap: bağlam oturumdan
        var weatherConditions = await _lookupRepository.GetWeatherConditionsAsync(cancellationToken);
        var timesOfDay = await _lookupRepository.GetTimesOfDayAsync(cancellationToken);
        var styles = await _lookupRepository.GetStylesAsync(cancellationToken);
        var timeOfDay = timesOfDay.First(timeOfDayItem => timeOfDayItem.Id == session.TimeOfDayId);
        var context = new RecommendationContext
        {
            FeelsLikeTemp = session.FeelsLikeTemp,
            WeatherCondition = weatherConditions.First(condition => condition.Id == session.WeatherConditionId).Value,
            TimeOfDay = timeOfDay.Value,
            IsDaytime = timeOfDay.IsDaytime,
            EventStyle = styles.First(style => style.Id == session.EventStyleId).Value,
            WantsAccessories = session.WantsAccessories,
        };

        var clothingStatuses = await _lookupRepository.GetClothingStatusesAsync(cancellationToken);
        var approvedStatusId = clothingStatuses.First(status => status.Value == ClothingStatusValues.Approved).Id;
        var approvedClothes = await _clothingRepository.GetApprovedAsync(wardrobeId, approvedStatusId, cancellationToken);

        // Geçmiş yalnızca öğrenen yöntemde gider (sözleşme §7; Python diğer yöntemlerde dolu geçmişi reddeder).
        var learningHistory = new List<Comparison>();
        var historyClothes = new List<Clothe>();
        if (methodValue == MethodValues.Learned)
        {
            var learningResultIds = resultStatuses
                .Where(resultStatus => ResultStatusValues.LearningResultKeys.Contains(resultStatus.ResultKey))
                .Select(resultStatus => resultStatus.Id)
                .ToList();
            learningHistory = await _comparisonRepository.GetLearningHistoryAsync(userId, learningResultIds, cancellationToken);
            var historyItemIds = RecommendationRequestBuilder.CollectHistoryItemIds(learningHistory);
            if (historyItemIds.Count > 0)
                historyClothes = await _clothingRepository.GetByIdsAsync(wardrobeId, historyItemIds, cancellationToken);
        }

        var lookups = RecommendationLookups.Create(
            await _lookupRepository.GetSubtypesAsync(cancellationToken),
            categories,
            await _lookupRepository.GetColorsAsync(cancellationToken),
            await _lookupRepository.GetTonesAsync(cancellationToken),
            styles,
            clothingStatuses,
            weatherConditions,
            resultStatuses);

        // Dolap ve geçmiş /recommend ile aynı kurallarla kurulur (RecommendationRequestBuilder değişmedi).
        var recommendationParts = RecommendationRequestBuilder.Build(
            userId, context, approvedClothes, learningHistory, historyClothes, lookups);
        if (recommendationParts.Wardrobe.Count < approvedClothes.Count
            || recommendationParts.History.Count < learningHistory.Count)
        {
            _logger.LogWarning(
                "Değiştirme isteği eksik gönderildi (kullanıcı {UserId}): dolap {SentItems}/{ApprovedItems} parça, geçmiş {SentHistory}/{LearningHistory} karar.",
                userId, recommendationParts.Wardrobe.Count, approvedClothes.Count,
                recommendationParts.History.Count, learningHistory.Count);
        }

        var swapRequest = new OutfitSwapRequest
        {
            UserId = userId,
            Method = methodValue,
            Context = context,
            CurrentOutfit = currentOutfit,
            TargetCategory = isAccessory ? null : targetCategory,
            TargetAccessoryId = isAccessory ? targetItemId : null,
            ExcludedItemIds = SwapPlanner.ExcludedItemIds(targetItemId, outfitChanges),
            Wardrobe = recommendationParts.Wardrobe,
            History = recommendationParts.History,
        };

        var swapResult = await _outfitRecommender.SwapAsync(swapRequest, cancellationToken);
        if (!swapResult.HasAlternative)
            return new SwapItemResponse { NewItem = null, NoAlternative = true };

        // 6) Önerilen parçanın kontrolü
        var newItemId = swapResult.NewItemId!.Value;
        var newItem = approvedClothes.FirstOrDefault(clothe => clothe.Id == newItemId);
        if (newItem is null
            || newItem.CategoryId != targetCategoryId
            || swapRequest.ExcludedItemIds.Contains(newItemId)
            || currentOutfit.ItemIds.Contains(newItemId)
            || currentOutfit.AccessoryIds.Contains(newItemId))
        {
            _logger.LogWarning(
                "Python /swap uygun olmayan parça önerdi (kart {ComparisonId}, parça {NewItemId}, kategori {TargetCategory}).",
                comparison.Id, newItemId, targetCategory);
            throw new AppException(502, ErrorCodes.RecommendationFailed, ErrorMessages.RecommendationFailed);
        }

        outfitChangeToAdd.NewItemId = newItemId;

        // 7) Görsel bağlantısı (yazmadan önce)
        var imageUrl = newItem.ImagePath is null
            ? null
            : await _imageStorage.CreateSignedUrlAsync(newItem.ImagePath, cancellationToken);

        // 8) Koşullu ekleme (son adım)
        await AddOutfitChangeOrThrowAsync(outfitChangeToAdd, comparison.ResultId, cancellationToken);

        return new SwapItemResponse { NewItem = new SwapNewItem { Id = newItemId, ImageUrl = imageUrl } };
    }

    private async Task AddOutfitChangeOrThrowAsync(
        OutfitChange outfitChange, long expectedResultId, CancellationToken cancellationToken)
    {
        var isAdded = await _comparisonRepository.TryAddOutfitChangeAsync(outfitChange, expectedResultId, cancellationToken);
        if (!isAdded)
            throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);
    }
}
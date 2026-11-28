using DolApp.Application.Interfaces;
using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Constants;
using DolApp.Core.Errors;
using MediatR;

namespace DolApp.Application.UseCases.Comparisons.SelectOutfit;

/// Kart seçimi (FR-20; S7). Akış:
///   1) Kart kullanıcınınsa getirilir; değilse ya da yoksa 404 not_found (T-17).
///   2) Tek kartta seçim yok: 400 invalid_request (uygulama tek kartta bu ucu çağırmaz).
///   3) Kart cevap beklemiyorsa (seçilmiş, reddedilmiş ya da yeni istekle TEPKISIZ olmuş) 409 already_answered.
///   4) Seçilen taraf left_method_id ile yönteme çevrilir: KURAL_SECILDI ya da OGRENEN_SECILDI.
///   5) Cevap önceden hazırlanır: seçilen kombin ve aksesuarlar, görseller süreli bağlantıyla. Yazmadan önce yapılır;
///      depolama hata verirse seçim kaydedilmemiş olur ve kullanıcı tekrar deneyebilir (sonra yapılsaydı seçim
///      kaydedilmiş, cevap gelmemiş, tekrar deneme 409 almış olurdu).
///   6) Koşullu güncelleme: "yalnızca hâlâ BEKLIYOR ise" sonuç ve selected_at yazılır. Aynı anda gelen ikinci istek
///      (çift tıklama, T-23) güncelleyecek satır bulamaz ve 409 already_answered alır. 3. adım yalnızca hızlı yoldur;
///      asıl güvence bu tek komuttur. Son adım budur; ondan sonra hata verebilecek bir şey yoktur.

public class SelectOutfitHandler : IRequestHandler<SelectOutfitRequest, SelectOutfitResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IComparisonRepository _comparisonRepository;
    private readonly IWardrobeRepository _wardrobeRepository;
    private readonly IClothingRepository _clothingRepository;
    private readonly ILookupRepository _lookupRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SelectOutfitHandler(
        ICurrentUser currentUser,
        IComparisonRepository comparisonRepository,
        IWardrobeRepository wardrobeRepository,
        IClothingRepository clothingRepository,
        ILookupRepository lookupRepository,
        IImageStorage imageStorage,
        IDateTimeProvider dateTimeProvider)
    {
        _currentUser = currentUser;
        _comparisonRepository = comparisonRepository;
        _wardrobeRepository = wardrobeRepository;
        _clothingRepository = clothingRepository;
        _lookupRepository = lookupRepository;
        _imageStorage = imageStorage;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<SelectOutfitResponse> Handle(SelectOutfitRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        // 1) Sahiplik
        var comparison = await _comparisonRepository.GetForUserAsync(request.ComparisonId, userId, cancellationToken)
            ?? throw new AppException(404, ErrorCodes.NotFound, ErrorMessages.NotFound);

        // 2) Tek kart
        if (ComparisonRules.IsSingleCard(comparison))
            throw new AppException(400, ErrorCodes.InvalidRequest, ErrorMessages.InvalidRequest);

        // 3) Hâlâ cevap bekliyor mu (hızlı yol)
        var resultStatuses = await _lookupRepository.GetResultStatusesAsync(cancellationToken);
        var pendingResultId = resultStatuses.First(resultStatus => resultStatus.Value == ResultStatusValues.Pending).Id;
        if (comparison.ResultId != pendingResultId)
            throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);

        // 4) Taraf → yöntem → sonuç
        var methods = await _lookupRepository.GetMethodsAsync(cancellationToken);
        var ruleMethodId = methods.First(method => method.Value == MethodValues.Rule).Id;
        var side = request.Side!;   // validator "left" ya da "right" olduğunu garanti eder
        var selectedResultValue = ComparisonRules.IsRuleSide(comparison, side, ruleMethodId)
            ? ResultStatusValues.RuleSelected
            : ResultStatusValues.LearnedSelected;
        var selectedResultId = resultStatuses.First(resultStatus => resultStatus.Value == selectedResultValue).Id;

        // 5) Cevap: yalnızca seçilen kombinin ve aksesuarların parçaları okunur
        var outfitItemIds = ComparisonRules.OutfitOfSide(comparison, side, ruleMethodId);
        var accessoryIds = comparison.Accessories ?? new List<long>();
        var wardrobeId = await _wardrobeRepository.GetWardrobeIdByUserIdAsync(userId, cancellationToken)
            ?? throw new AppException(404, ErrorCodes.NotFound, ErrorMessages.NotFound);
        var clothes = await _clothingRepository.GetByIdsAsync(
            wardrobeId, outfitItemIds.Concat(accessoryIds).Distinct().ToList(), cancellationToken);
        var clothesById = clothes.ToDictionary(clothe => clothe.Id);

        // Kartın diğer kombininin parçaları sözlükte olmadığı için onların görseli istenmez.
        var imagePaths = ComparisonCardMapper.CollectImagePaths(comparison, clothesById);
        IReadOnlyDictionary<string, string> imageUrls = imagePaths.Count == 0
            ? new Dictionary<string, string>()
            : await _imageStorage.CreateSignedUrlsAsync(imagePaths, cancellationToken);

        // 6) Koşullu güncelleme (tek komut, son adım)
        var isSelected = await _comparisonRepository.TrySelectAsync(
            comparison.Id, pendingResultId, selectedResultId, _dateTimeProvider.UtcNow, cancellationToken);
        if (!isSelected)
            throw new AppException(409, ErrorCodes.AlreadyAnswered, ErrorMessages.AlreadyAnswered);

        return new SelectOutfitResponse
        {
            ComparisonId = comparison.Id,
            Outfit = ComparisonCardMapper.ToOutfitItems(outfitItemIds, clothesById, imageUrls),
            Accessories = ComparisonCardMapper.ToAccessoryItems(accessoryIds, clothesById, imageUrls),
        };
    }
}
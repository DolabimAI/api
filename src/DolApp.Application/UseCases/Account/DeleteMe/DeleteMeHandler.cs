using DolApp.Application.Interfaces;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using MediatR;
using Microsoft.Extensions.Logging;

namespace DolApp.Application.UseCases.Account.DeleteMe;

/// Hesap silme (S10; API belgesi bölüm 1, A9). Sıra:
///   1) Depodaki görseller: dolaptaki görseli olan bütün parçaların (taslak, onaylı, silinmiş) görselleri silinir.
///   2) Supabase giriş hesabı silinir.
///   3) Tek işlem: users satırında ad, soyad, e-posta, doğum tarihi ve Şehrim boşaltılır, is_deleted ve deleted_at
///      yazılır; parçaların image_path'i boşaltılır. Parça ve karşılaştırma satırlarına başka dokunulmaz (araştırma verisi).
/// Bir adım başarısız olursa 502 account_deletion_failed ve hesap işaretlenmez. Her adım tekrar çalıştırılabilir
/// (olmayan görsel ve olmayan giriş hesabı hata vermez); bu yüzden tekrar çağrı kalan adımları tamamlar.
/// Hesap işaretlenene kadar token geçerli kaldığı için tekrar çağrı yapılabilir; işaretlendikten sonra her istek 401.
/// Bilinen sınır: veritabanında satırı olmayan bir görsel (ör. yarıda kalmış analiz) depoda kalabilir.

public class DeleteMeHandler : IRequestHandler<DeleteMeRequest, DeleteMeResponse>
{
    private readonly ICurrentUser _currentUser;
    private readonly IUserRepository _userRepository;
    private readonly IWardrobeRepository _wardrobeRepository;
    private readonly IClothingRepository _clothingRepository;
    private readonly IImageStorage _imageStorage;
    private readonly IAuthService _authService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<DeleteMeHandler> _logger;

    public DeleteMeHandler(
        ICurrentUser currentUser,
        IUserRepository userRepository,
        IWardrobeRepository wardrobeRepository,
        IClothingRepository clothingRepository,
        IImageStorage imageStorage,
        IAuthService authService,
        IDateTimeProvider dateTimeProvider,
        ILogger<DeleteMeHandler> logger)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _wardrobeRepository = wardrobeRepository;
        _clothingRepository = clothingRepository;
        _imageStorage = imageStorage;
        _authService = authService;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<DeleteMeResponse> Handle(DeleteMeRequest request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;
        var user = await _userRepository.GetActiveForUpdateAsync(userId, cancellationToken)
            ?? throw new AppException(401, ErrorCodes.Unauthorized, ErrorMessages.Unauthorized);

        var wardrobeId = await _wardrobeRepository.GetWardrobeIdByUserIdAsync(userId, cancellationToken);
        var clothesWithImage = wardrobeId is null
            ? new List<Clothe>()
            : await _clothingRepository.GetWithImageForUpdateAsync(wardrobeId.Value, cancellationToken);

        try
        {
            // 1) Görseller
            foreach (var clothe in clothesWithImage)
                await _imageStorage.DeleteAsync(clothe.ImagePath!, cancellationToken);

            // 2) Giriş hesabı
            await _authService.DeleteUserAsync(userId, cancellationToken);

            // 3) Veritabanı, tek işlem. Parçalar ve kullanıcı aynı DbContext'te takipte olduğu için
            //    bu SaveChanges ikisini birlikte yazar.
            foreach (var clothe in clothesWithImage)
                clothe.ImagePath = null;

            user.FirstName = null;
            user.LastName = null;
            user.Email = null;
            user.BirthDate = null;
            user.DefaultCityId = null;
            user.DefaultDistrictId = null;
            user.IsDeleted = true;
            user.DeletedAt = _dateTimeProvider.UtcNow;

            await _userRepository.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not AppException && !cancellationToken.IsCancellationRequested)
        {
            // Ayrıntı yalnızca loga; kullanıcıya "tekrar dene" (tekrar çağrı kalan adımları tamamlar).
            _logger.LogError(exception, "Hesap silme yarıda kaldı (kullanıcı {UserId}).", userId);
            throw new AppException(502, ErrorCodes.AccountDeletionFailed, ErrorMessages.AccountDeletionFailed);
        }

        return new DeleteMeResponse();
    }
}
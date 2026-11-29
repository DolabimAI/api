using DolApp.Application.UseCases.Account.DeleteMe;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using DolApp.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace DolApp.Tests.UseCases.Account;

/// Hesap silme (C9): sıra görseller → giriş hesabı → users satırı. Bir adım başarısız olursa 502 ve hesap
/// işaretlenmez; tekrar çağrı kalan adımları tamamlar. Gerçek Supabase'e ve veritabanına gidilmez.

public class DeleteMeHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const long WardrobeId = 7;

    private readonly FakeAuthService _fakeAuthService = new();
    private readonly FakeUserRepository _fakeUserRepository = new();
    private readonly FakeWardrobeRepository _fakeWardrobeRepository = new() { WardrobeId = WardrobeId };
    private readonly FakeClothingRepository _fakeClothingRepository = new();
    private readonly FakeImageStorage _fakeImageStorage = new();
    private readonly FakeDateTimeProvider _fakeDateTimeProvider = new();

    public DeleteMeHandlerTests()
    {
        _fakeUserRepository.ExistingUser = new User
        {
            Id = UserId,
            FirstName = "Ayşe",
            LastName = "Yılmaz",
            Email = "ayse@ornek.com",
            BirthDate = new DateOnly(2002, 5, 14),
            DefaultCityId = 34,
            DefaultDistrictId = 442,
            IsConsentAccepted = true,
        };
        _fakeClothingRepository.ClothesWithImage.Add(new Clothe { Id = 1, WardrobeId = WardrobeId, ImagePath = $"{UserId}/a.webp" });
        _fakeClothingRepository.ClothesWithImage.Add(new Clothe { Id = 2, WardrobeId = WardrobeId, ImagePath = $"{UserId}/b.webp" });
    }

    [Fact]
    public async Task Handle_DeletesImagesAndAuthAccount_AndClearsPersonalData()
    {
        await CreateHandler().Handle(new DeleteMeRequest(), CancellationToken.None);

        var user = _fakeUserRepository.ExistingUser!;
        Assert.Equal(new[] { $"{UserId}/a.webp", $"{UserId}/b.webp" }, _fakeImageStorage.DeletedPaths);
        Assert.Equal(new[] { UserId }, _fakeAuthService.DeletedUserIds);
        Assert.True(user.IsDeleted);
        Assert.Equal(_fakeDateTimeProvider.UtcNow, user.DeletedAt);
        Assert.Null(user.FirstName);
        Assert.Null(user.LastName);
        Assert.Null(user.Email);
        Assert.Null(user.BirthDate);
        Assert.Null(user.DefaultCityId);
        Assert.Null(user.DefaultDistrictId);
        Assert.All(_fakeClothingRepository.ClothesWithImage, clothe => Assert.Null(clothe.ImagePath));
        Assert.Equal(1, _fakeUserRepository.SaveChangesCount);
    }

    [Fact]
    public async Task Handle_WhenImageDeletionFails_Returns502_AndTouchesNothingElse()
    {
        _fakeImageStorage.DeleteException = new InvalidOperationException("Depo hatası (sahte)");

        var appException = await Assert.ThrowsAsync<AppException>(
            () => CreateHandler().Handle(new DeleteMeRequest(), CancellationToken.None));

        Assert.Equal(502, appException.StatusCode);
        Assert.Equal(ErrorCodes.AccountDeletionFailed, appException.Code);
        Assert.Empty(_fakeAuthService.DeletedUserIds);
        Assert.False(_fakeUserRepository.ExistingUser!.IsDeleted);
        Assert.Equal(0, _fakeUserRepository.SaveChangesCount);
    }

    [Fact]
    public async Task Handle_WhenAuthDeletionFails_Returns502_AndRetryCompletes()
    {
        _fakeAuthService.DeleteUserException = new InvalidOperationException("Supabase hatası (sahte)");

        var appException = await Assert.ThrowsAsync<AppException>(
            () => CreateHandler().Handle(new DeleteMeRequest(), CancellationToken.None));

        // İlk çağrı: görseller silindi, hesap işaretlenmedi.
        Assert.Equal(502, appException.StatusCode);
        Assert.Equal(2, _fakeImageStorage.DeletedPaths.Count);
        Assert.False(_fakeUserRepository.ExistingUser!.IsDeleted);
        Assert.Equal(0, _fakeUserRepository.SaveChangesCount);

        // Tekrar çağrı: Supabase düzeldi, kalan adımlar tamamlanır.
        _fakeAuthService.DeleteUserException = null;
        await CreateHandler().Handle(new DeleteMeRequest(), CancellationToken.None);

        Assert.Equal(new[] { UserId }, _fakeAuthService.DeletedUserIds);
        Assert.True(_fakeUserRepository.ExistingUser!.IsDeleted);
        Assert.Equal(1, _fakeUserRepository.SaveChangesCount);
    }

    [Fact]
    public async Task Handle_WhenDatabaseWriteFails_Returns502()
    {
        _fakeUserRepository.SaveChangesException = new InvalidOperationException("Veritabanı hatası (sahte)");

        var appException = await Assert.ThrowsAsync<AppException>(
            () => CreateHandler().Handle(new DeleteMeRequest(), CancellationToken.None));

        Assert.Equal(502, appException.StatusCode);
        Assert.Equal(ErrorCodes.AccountDeletionFailed, appException.Code);
        Assert.Equal(0, _fakeUserRepository.SaveChangesCount);
    }

    private DeleteMeHandler CreateHandler() => new(
        new FakeCurrentUser(UserId),
        _fakeUserRepository,
        _fakeWardrobeRepository,
        _fakeClothingRepository,
        _fakeImageStorage,
        _fakeAuthService,
        _fakeDateTimeProvider,
        NullLogger<DeleteMeHandler>.Instance);
}
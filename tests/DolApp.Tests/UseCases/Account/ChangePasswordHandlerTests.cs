using DolApp.Application.UseCases.Account.ChangePassword;
using DolApp.Core.Entities;
using DolApp.Core.Errors;
using DolApp.Tests.Fakes;

namespace DolApp.Tests.UseCases.Account;

/// Şifre değiştirme (C9): mevcut şifre giriş denenerek kontrol edilir; yanlışsa yeni şifre yazılmaz.

public class ChangePasswordHandlerTests
{
    private static readonly Guid UserId = Guid.Parse("11111111-2222-3333-4444-555555555555");

    private readonly FakeAuthService _fakeAuthService = new();
    private readonly FakeUserRepository _fakeUserRepository = new();

    public ChangePasswordHandlerTests()
    {
        _fakeUserRepository.ExistingUser = new User { Id = UserId, Email = "ayse@ornek.com" };
    }

    [Fact]
    public async Task Handle_WithCorrectCurrentPassword_UpdatesPassword()
    {
        await CreateHandler().Handle(
            new ChangePasswordRequest { CurrentPassword = "eski-sifre-1", NewPassword = "yeni-sifre-2" }, CancellationToken.None);

        Assert.Equal(new[] { (UserId, "yeni-sifre-2") }, _fakeAuthService.UpdatedPasswords);
    }

    [Fact]
    public async Task Handle_WithWrongCurrentPassword_Returns401_AndDoesNotUpdate()
    {
        _fakeAuthService.SignInException = new AppException(401, ErrorCodes.InvalidCredentials, ErrorMessages.InvalidCredentials);

        var appException = await Assert.ThrowsAsync<AppException>(() => CreateHandler().Handle(
            new ChangePasswordRequest { CurrentPassword = "yanlis-sifre", NewPassword = "yeni-sifre-2" }, CancellationToken.None));

        Assert.Equal(401, appException.StatusCode);
        Assert.Equal(ErrorCodes.InvalidCredentials, appException.Code);
        Assert.Empty(_fakeAuthService.UpdatedPasswords);
    }

    private ChangePasswordHandler CreateHandler() =>
        new(new FakeCurrentUser(UserId), _fakeUserRepository, _fakeAuthService);
}
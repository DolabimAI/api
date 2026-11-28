using DolApp.Application.UseCases.Account.ChangePassword;
using DolApp.Core.Errors;

namespace DolApp.Tests.UseCases.Account;

/// Şifre değiştirme gövdesi: iki alan zorunlu; yeni şifre mevcut şifreyle aynı olamaz.

public class ChangePasswordValidatorTests
{
    private readonly ChangePasswordValidator _validator = new();

    [Fact]
    public void Validate_DifferentPasswords_IsValid()
    {
        var result = _validator.Validate(new ChangePasswordRequest { CurrentPassword = "eski-sifre-1", NewPassword = "yeni-sifre-2" });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null, "yeni-sifre-2")]
    [InlineData("", "yeni-sifre-2")]
    [InlineData("eski-sifre-1", null)]
    [InlineData("eski-sifre-1", "")]
    public void Validate_MissingField_ReturnsRequiredFields(string? currentPassword, string? newPassword)
    {
        var result = _validator.Validate(new ChangePasswordRequest { CurrentPassword = currentPassword, NewPassword = newPassword });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.RequiredFields, error.ErrorCode);
    }

    [Fact]
    public void Validate_SamePassword_ReturnsSamePassword()
    {
        var result = _validator.Validate(new ChangePasswordRequest { CurrentPassword = "ayni-sifre-1", NewPassword = "ayni-sifre-1" });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.SamePassword, error.ErrorCode);
    }
}
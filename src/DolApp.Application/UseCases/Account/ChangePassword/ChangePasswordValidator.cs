using DolApp.Core.Errors;
using FluentValidation;

namespace DolApp.Application.UseCases.Account.ChangePassword;

/// İki alan da zorunlu (400 required_fields). Yeni şifre mevcut şifreyle aynı olamaz (400 same_password).
/// Mevcut şifre boşsa yalnızca onun hatası döner (boş değerle "aynı" sayılmaz).
/// Şifrenin gücü Supabase'in kuralıyla kontrol edilir (400 weak_password, handler'dan).

public class ChangePasswordValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordValidator()
    {
        RuleFor(request => request.CurrentPassword)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(ErrorMessages.RequiredFields);

        RuleFor(request => request.NewPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(ErrorMessages.RequiredFields)
            .NotEqual(request => request.CurrentPassword).WithErrorCode(ErrorCodes.SamePassword).WithMessage(ErrorMessages.SamePassword);
    }
}
using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Errors;
using FluentValidation;

namespace DolApp.Application.UseCases.Comparisons.CompleteComparison;

/// decision zorunlu ve yalnızca "liked" ya da "not_liked" olabilir (küçük harf). Kartın durumu
/// (seçilmiş mi, tek kart mı, zaten sonuçlanmış mı) handler'da kontrol edilir (veritabanı gerekir).

public class CompleteComparisonValidator : AbstractValidator<CompleteComparisonRequest>
{
    public CompleteComparisonValidator()
    {
        RuleFor(request => request.ComparisonId)
            .GreaterThan(0).WithErrorCode(ErrorCodes.InvalidId).WithMessage(ErrorMessages.InvalidId);

        RuleFor(request => request.Decision)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(ErrorMessages.RequiredFields)
            .Must(decision => decision == ComparisonOutcome.Liked || decision == ComparisonOutcome.NotLiked)
                .WithErrorCode(ErrorCodes.InvalidRequest).WithMessage(ErrorMessages.InvalidRequest);
    }
}
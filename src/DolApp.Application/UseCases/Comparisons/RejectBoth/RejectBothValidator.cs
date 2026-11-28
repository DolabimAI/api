using DolApp.Core.Errors;
using FluentValidation;

namespace DolApp.Application.UseCases.Comparisons.RejectBoth;

/// Yalnızca id kontrolü. Kartın kime ait olduğu, tek kart olup olmadığı ve hâlâ cevap bekleyip beklemediği
/// handler'da kontrol edilir (veritabanı gerekir).

public class RejectBothValidator : AbstractValidator<RejectBothRequest>
{
    public RejectBothValidator()
    {
        RuleFor(request => request.ComparisonId)
            .GreaterThan(0).WithErrorCode(ErrorCodes.InvalidId).WithMessage(ErrorMessages.InvalidId);
    }
}
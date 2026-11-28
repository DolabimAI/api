using DolApp.Application.UseCases.Comparisons.Common;
using DolApp.Core.Errors;
using FluentValidation;

namespace DolApp.Application.UseCases.Comparisons.SelectOutfit;

/// side zorunlu ve yalnızca "left" ya da "right" olabilir (küçük harf). Kartın kime ait olduğu, tek kart olup olmadığı
/// ve hâlâ cevap bekleyip beklemediği handler'da kontrol edilir (veritabanı gerekir).

public class SelectOutfitValidator : AbstractValidator<SelectOutfitRequest>
{
    public SelectOutfitValidator()
    {
        RuleFor(request => request.ComparisonId)
            .GreaterThan(0).WithErrorCode(ErrorCodes.InvalidId).WithMessage(ErrorMessages.InvalidId);

        RuleFor(request => request.Side)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(ErrorMessages.RequiredFields)
            .Must(side => side == ComparisonRules.Left || side == ComparisonRules.Right)
                .WithErrorCode(ErrorCodes.InvalidRequest).WithMessage(ErrorMessages.InvalidRequest);
    }
}
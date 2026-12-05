using DolApp.Core.Errors;
using FluentValidation;

namespace DolApp.Application.UseCases.Comparisons.SwapItem;

/// Gövde kuralları (C8, karar 3):
///   - categoryId ile accessoryId ikisi birden ya da hiçbiri yoksa → required_fields
///   - accessoryId var ama action yoksa → required_fields
///   - action "change" ya da "remove" değilse, ya da categoryId ile gönderildiyse → invalid_request
///   - id'ler 0 ya da negatifse → invalid_id
/// Kategorinin ya da aksesuarın kombinde olup olmadığı ve kartın durumu handler'da kontrol edilir (veritabanı gerekir).

public class SwapItemValidator : AbstractValidator<SwapItemRequest>
{
    public SwapItemValidator()
    {
        RuleFor(request => request.ComparisonId)
            .GreaterThan(0).WithErrorCode(ErrorCodes.InvalidId).WithMessage(ErrorMessages.InvalidId);

        RuleFor(request => request)
            .Must(request => (request.CategoryId is null) != (request.AccessoryId is null))
            .OverridePropertyName("body")
            .WithErrorCode(ErrorCodes.RequiredFields).WithMessage(ErrorMessages.RequiredFields);

        // Ana parça
        When(request => request.CategoryId is not null && request.AccessoryId is null, () =>
        {
            RuleFor(request => request.CategoryId)
                .GreaterThan(0).WithErrorCode(ErrorCodes.InvalidId).WithMessage(ErrorMessages.InvalidId);

            RuleFor(request => request.Action)
                .Null().WithErrorCode(ErrorCodes.InvalidRequest).WithMessage(ErrorMessages.InvalidRequest);
        });

        // Aksesuar
        When(request => request.AccessoryId is not null && request.CategoryId is null, () =>
        {
            RuleFor(request => request.AccessoryId)
                .GreaterThan(0).WithErrorCode(ErrorCodes.InvalidId).WithMessage(ErrorMessages.InvalidId);

            RuleFor(request => request.Action)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithErrorCode(ErrorCodes.RequiredFields).WithMessage(ErrorMessages.RequiredFields)
                .Must(action => action == SwapItemRequest.ChangeAction || action == SwapItemRequest.RemoveAction)
                    .WithErrorCode(ErrorCodes.InvalidRequest).WithMessage(ErrorMessages.InvalidRequest);
        });
    }
}
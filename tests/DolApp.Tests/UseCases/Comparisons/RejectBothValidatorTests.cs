using DolApp.Application.UseCases.Comparisons.RejectBoth;
using DolApp.Core.Errors;

namespace DolApp.Tests.UseCases.Comparisons;

/// reject-both gövdesiz; yalnızca adresteki id kontrol edilir.

public class RejectBothValidatorTests
{
    private readonly RejectBothValidator _validator = new();

    [Fact]
    public void Validate_PositiveComparisonId_IsValid()
    {
        var result = _validator.Validate(new RejectBothRequest { ComparisonId = 5 });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ZeroComparisonId_ReturnsInvalidId()
    {
        var result = _validator.Validate(new RejectBothRequest { ComparisonId = 0 });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.InvalidId, error.ErrorCode);
    }
}
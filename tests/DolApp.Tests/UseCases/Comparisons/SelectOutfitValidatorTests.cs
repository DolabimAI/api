using DolApp.Application.UseCases.Comparisons.SelectOutfit;
using DolApp.Core.Errors;

namespace DolApp.Tests.UseCases.Comparisons;

/// select gövdesi: side boşsa required_fields, "left" / "right" dışındaysa invalid_request; id adresten, 0 olamaz.

public class SelectOutfitValidatorTests
{
    private readonly SelectOutfitValidator _validator = new();

    [Theory]
    [InlineData("left")]
    [InlineData("right")]
    public void Validate_AcceptsLeftAndRight(string side)
    {
        var result = _validator.Validate(new SelectOutfitRequest { ComparisonId = 5, Side = side });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_MissingSide_ReturnsRequiredFields(string? side)
    {
        var result = _validator.Validate(new SelectOutfitRequest { ComparisonId = 5, Side = side });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.RequiredFields, error.ErrorCode);
    }

    [Theory]
    [InlineData("LEFT")]
    [InlineData("middle")]
    public void Validate_UnknownSide_ReturnsInvalidRequest(string side)
    {
        var result = _validator.Validate(new SelectOutfitRequest { ComparisonId = 5, Side = side });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.InvalidRequest, error.ErrorCode);
    }

    [Fact]
    public void Validate_ZeroComparisonId_ReturnsInvalidId()
    {
        var result = _validator.Validate(new SelectOutfitRequest { ComparisonId = 0, Side = "left" });

        var error = Assert.Single(result.Errors);
        Assert.Equal(ErrorCodes.InvalidId, error.ErrorCode);
    }
}